using System.Text.Json;
using Application.Commands.User.Notifications.MarkAllAsRead;
using Application.Commands.User.Notifications.MarkAsRead;
using Application.Commands.User.Notifications.SetNotificationSettings;
using Application.Commands.User.Notifications.UnsubscribeFromMail;
using Application.Commands.User.Settings.UpdateSettings;
using Application.Commands.User.Users.DeleteUserData;
using Application.Consumers.Notifications.NotificationRequested;
using Application.Queries.User.Me;
using Application.Queries.User.Notifications.GetNotificationSettings;
using Application.Queries.User.Notifications.GetNotifications;
using Domain.Models.Notifications;
using Domain.Models.Notifications.Enums;
using Microsoft.EntityFrameworkCore;
using Tests.Integration.Infra;

namespace Tests.Integration;

// The news of the campaigns (notification.requested): how they fold, reach the site and are mailed.
public class NotificationTests : IAsyncLifetime
{
    private readonly World _world = new();
    private readonly Guid _campaign = Guid.NewGuid();
    private Guid _lira;
    private Guid _borin;

    public async Task InitializeAsync()
    {
        await _world.InitializeAsync();
        (_lira, _borin) = (await _world.User("Lira"), await _world.User("Borin"));
    }

    public Task DisposeAsync() => _world.DisposeAsync();

    private NotificationRequestedEvent News(string code, string args = "{}", string? id = null, Guid? by = null, bool mail = true, params Guid[] to)
        => new(id ?? Guid.NewGuid().ToString(), to.Length > 0 ? to : [_lira], code, JsonSerializer.Deserialize<JsonElement>(args), "/campaigns/1", _campaign, by, mail);

    private async Task<GetNotificationsQuery.Item[]> Items(Guid user) => (await _world.Ok(user, new GetNotificationsQuery { Pagination = new() })).Items.ToArray();
    private async Task<int> Unread(Guid user) => (await _world.Ok(user, new GetMeQuery())).UnreadNotifications;
    private Task<List<Notification>> Rows(Guid user) => _world.Data(d => d.Notifications.AsNoTracking().Where(n => n.UserId == user).ToListAsync());
    private Task<NotificationLetter?> Letter() => _world.Inbox(i => i.ClaimLetterAsync(default));
    private void Pass(int minutes) => _world.Time.Now = _world.Time.Now.AddMinutes(minutes);

    private static string Text(GetNotificationsQuery.Item item) => item.EventArgs!.Value.GetProperty("name").GetString()!;

    [Fact]
    public async Task EventsAtOnce_AreOneRow_AndThePageIsToldOfEach()
    {
        await Task.WhenAll(Enumerable.Range(1, 8).Select(i => _world.Receive(News("item.given", $$"""{"name":"{{i}}"}""", by: _borin))));

        var item = Assert.Single(await Items(_lira));
        Assert.Equal((NotificationKind.Campaign, "item.given", 8, "/campaigns/1", _campaign, _borin),
            (item.Kind, item.Code, item.Count, item.Link, item.CampaignId!.Value, item.Actor!.Id));
        Assert.Null(item.Args);
        Assert.Equal(1, await Unread(_lira));

        // The same id each time, and one alone is the first: by it the page counts.
        Assert.All(_world.Shown, s => Assert.Equal((_lira, item.Id), (s.User, s.Item.Id)));
        Assert.Equal(Enumerable.Range(1, 8), _world.Shown.Select(s => s.Item.Count).Order());
        // What the page is told is what it reads after.
        var last = _world.Shown.Single(s => s.Item.Count == 8).Item;
        Assert.Equal((Text(item), item.CreatedAt), (Text(last), last.CreatedAt));
    }

    [Fact]
    public async Task AnEventBroughtAgain_IsOne_AndNewOnlyToWhomItDidNotReach()
    {
        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => _world.Receive(News("item.given", id: "e"))));
        Assert.Equal(1, Assert.Single(await Items(_lira)).Count);
        Assert.Single(_world.Shown);

        await _world.Receive(News("item.given", id: "e", to: [_lira, _borin, _borin]));
        Assert.Equal((1, 1), (Assert.Single(await Items(_lira)).Count, Assert.Single(await Items(_borin)).Count));
        Assert.Equal([_lira, _borin], _world.Shown.Select(s => s.User));

        // Read, and past the time to fold: still the same event.
        await _world.Ok(_lira, new MarkAllNotificationsAsReadCommand());
        Pass(60);
        await _world.Receive(News("item.given", id: "e"));
        Assert.Single(await Items(_lira));
    }

    [Fact]
    public async Task WhatFolds_IsTheSameUnreadNews_ForAWhile()
    {
        const string one = """{"name":"A","n":1}""", other = """{"name":"B","n":1}""";
        await _world.Receive(News("quest.done", one));
        await _world.Receive(News("quest.done", other));
        Assert.Equal(2, (await Items(_lira)).Length);
        // The same, whatever the order of its fields.
        await _world.Receive(News("quest.done", """{"n":1,"name":"A"}"""));
        Assert.Equal([("A", 2), ("B", 1)], (await Items(_lira)).Select(i => (Text(i), i.Count)).Order());

        await _world.Ok(_lira, new MarkAsReadNotificationCommand { NotificationId = (await Items(_lira)).Single(i => Text(i) == "A").Id });
        await _world.Receive(News("quest.done", one));
        Assert.Equal(3, (await Items(_lira)).Length);

        Pass(11);
        await _world.Receive(News("quest.done", one));
        Assert.Equal(4, (await Items(_lira)).Length);
    }

    [Fact]
    public async Task ReadingWhileMoreComes_LosesNoEvent()
    {
        await _world.Receive(News("item.given"));
        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => i % 2 == 0
            ? _world.Receive(News("item.given"))
            : _world.Ok(_lira, new MarkAllNotificationsAsReadCommand())));
        var rows = await Rows(_lira);
        Assert.Equal(11, rows.Sum(n => n.Count));
        Assert.InRange(rows.Count(n => !n.IsRead), 0, 1);
        Assert.All(rows, n => Assert.Equal(n.IsRead, n.ReadAt != null));
    }

    [Fact]
    public async Task ASenderWithoutAProfile_IsNobody_AndSoIsARecipient()
    {
        await _world.Receive(News("item.given", by: Guid.NewGuid(), to: [Guid.NewGuid(), _lira]));
        Assert.Null(Assert.Single(await Items(_lira)).Actor);
        // Into the same row, by one who is here, and again by one who isn't.
        await _world.Receive(News("item.given", by: _borin));
        Assert.Equal(_borin, Assert.Single(await Items(_lira)).Actor!.Id);
        await _world.Receive(News("item.given", by: Guid.NewGuid()));
        Assert.Equal((3, null), (Assert.Single(await Items(_lira)).Count, Assert.Single(await Items(_lira)).Actor));
        Assert.Equal(3, _world.Shown.Count);
    }

    [Fact]
    public async Task SwitchedOffOnTheSite_IsNotThere_AndIsMailedAllTheSame()
    {
        await _world.Ok(_lira, new SetNotificationSettingsCommand { Kinds = [new() { Code = "session.moved", Site = false }, new() { Code = "item.given", Site = false }] });
        await _world.Receive(News("session.moved"));
        // Neither shown nor mailed: nothing is kept of it.
        await _world.Receive(News("item.given"));

        var row = Assert.Single(await Rows(_lira));
        Assert.False(row.OnSite);
        Assert.Empty(await Items(_lira));
        Assert.Equal(0, await Unread(_lira));
        Assert.Empty(_world.Shown);
        Assert.Equal("notification.not-found", await _world.No(_lira, new MarkAsReadNotificationCommand { NotificationId = row.Id }));
        await _world.Ok(_lira, new MarkAllNotificationsAsReadCommand());

        Pass(11);
        Assert.Equal(row.Id, Assert.Single((await Letter())!.Items).Id);
    }

    [Fact]
    public async Task WhatIsRead_IsNotMailed()
    {
        await _world.Receive(News("session.moved", """{"name":"A"}"""));
        await _world.Receive(News("session.moved", """{"name":"B"}"""));
        await _world.Receive(News("session.moved", """{"name":"C"}""", mail: false));
        var a = (await Items(_lira)).Single(i => Text(i) == "A").Id;
        await _world.Ok(_lira, new MarkAsReadNotificationCommand { NotificationId = a });
        var readAt = (await Rows(_lira)).Single(n => n.Id == a).ReadAt;
        // Read again it is as it was.
        await _world.Ok(_lira, new MarkAsReadNotificationCommand { NotificationId = a });
        Assert.Equal(readAt, (await Rows(_lira)).Single(n => n.Id == a).ReadAt);

        Assert.Null(await Letter());
        Pass(11);
        Assert.Contains("\"B\"", Assert.Single((await Letter())!.Items).EventArgs);

        await _world.Receive(News("session.moved", """{"name":"D"}"""));
        await _world.Ok(_lira, new MarkAllNotificationsAsReadCommand());
        Pass(30);
        Assert.Null(await Letter());
    }

    [Fact]
    public async Task ALetter_IsClaimedOnce_InTheLanguageOfTheSite()
    {
        await _world.Ok(_lira, new UpdateSettingsCommand { Locale = "ru" });
        await _world.Receive(News("session.moved", """{"name":"A"}"""));
        await _world.Receive(News("session.cancelled"));
        Pass(11);

        var claimed = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Letter()));
        var letter = Assert.Single(claimed, l => l != null)!;
        Assert.Equal((_lira, $"{_lira:N}@example.com", "ru", 2), (letter.UserId, letter.Email, letter.Language, letter.Items.Count));
        await _world.Inbox(async i => { await i.LetterSentAsync(letter, default); return true; });
        Pass(30);
        Assert.Null(await Letter());

        // What comes after the letter isn't hidden in what was mailed.
        await _world.Receive(News("session.moved", """{"name":"A"}"""));
        Assert.Equal(3, (await Items(_lira)).Length);
    }

    [Fact]
    public async Task ALetterThatDidNotGo_GoesWithTheNext_AndNotSooner()
    {
        await _world.Receive(News("session.moved"));
        Pass(11);
        var letter = (await Letter())!;
        await _world.Inbox(async i => { await i.ReleaseLetterAsync(letter, default); return true; });
        Assert.Null(await Letter());
        Pass(11);
        Assert.Equal(letter.Items.Single().Id, Assert.Single((await Letter())!.Items).Id);
    }

    [Fact]
    public async Task UnsubscribedByTheKeyOfALetter_OnesMailStops()
    {
        await _world.Receive(News("session.moved", to: [_lira, _borin]));
        Pass(11);
        var letters = new[] { (await Letter())!, (await Letter())! };
        await _world.Receive(News("session.cancelled", to: [_lira, _borin]));
        await _world.Ok(null, new UnsubscribeFromMailCommand { Key = _world.Keys.For(letters.Single(l => l.UserId == _lira).MailKey) });
        Assert.False((await _world.Ok(_lira, new GetNotificationSettingsQuery())).MailEnabled);
        Assert.True((await _world.Ok(_borin, new GetNotificationSettingsQuery())).MailEnabled);

        Pass(11);
        Assert.Equal(_borin, (await Letter())!.UserId);
        Assert.Null(await Letter());
        Assert.Equal("notification.unsubscribe-key-invalid", await _world.No(null, new UnsubscribeFromMailCommand { Key = _world.Keys.For(Guid.NewGuid()) }));
    }

    // Swallowed, it would be lost: the bus brings again only what has failed.
    [Fact]
    public async Task AFailure_ReachesTheBus_AndTheEventIsStillNew()
    {
        // JSON to us, and not to PostgreSQL.
        await Assert.ThrowsAnyAsync<Exception>(() => _world.Receive(News("quest.done", """{"name":"\u0000"}""", id: "e")));
        Assert.Empty(await Rows(_lira));
        await _world.Receive(News("quest.done", id: "e"));
        Assert.Single(await Items(_lira));
    }

    [Fact]
    public async Task ADeletedAccount_KeepsNoNews_AndGetsNone()
    {
        await _world.Receive(News("session.moved"));
        await _world.Ok(null, new DeleteUserDataCommand { UserId = _lira });
        await _world.Receive(News("session.moved"));
        Assert.Empty(await Rows(_lira));
        Assert.Equal((0, 0), (await _world.Data(d => d.NotificationSettings.CountAsync(s => s.UserId == _lira)), await _world.Data(d => d.NotificationEvents.CountAsync(e => e.UserId == _lira))));

        // One that came in while the account was being deleted: the letters of the others go on.
        await _world.Receive(News("session.moved", to: _borin));
        await _world.Data(d => d.Notifications.Where(n => n.UserId == _borin).ExecuteUpdateAsync(s => s.SetProperty(n => n.UserId, _lira)));
        Pass(11);
        Assert.Null(await Letter());
    }

    [Fact]
    public async Task OldNews_AreForgotten_AndTheRestStays()
    {
        await _world.Receive(News("session.moved", id: "e"));
        await _world.Data(async d =>
        {
            d.Notifications.Add(Notification.Create(_lira, "Welcome", "Come in", NotificationType.Individual, NotificationKind.Welcome).Match(n => n, _ => null!));
            await d.SaveChangesAsync(default);
        });
        Pass(91 * 24 * 60);
        await _world.Inbox(async i => { await i.DeleteOldAsync(default); return true; });
        Assert.Equal(NotificationKind.Welcome, Assert.Single(await Items(_lira)).Kind);
        Assert.Equal(0, await _world.Data(d => d.NotificationEvents.CountAsync()));
    }
}
