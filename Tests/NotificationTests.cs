using System.Reflection;
using System.Text.Json;
using Application.Commands.User.Notifications.MarkAsRead;
using Application.Commands.User.Notifications.SetNotificationSettings;
using Application.Consumers.Notifications.NotificationRequested;
using Application.Core.Notifications;
using Application.Core.Users;
using Application.Interfaces.Notifications;
using Application.Interfaces.Realtime;
using api.Core.Configuration.Middleware;
using Domain.Models.Notifications;
using EdjCase.JsonRpc.Router;
using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Tests;

// What needs no database: the message, the settings, the key of a letter. How events fold and letters are claimed is SQL
// (Tests.Integration).
public class NotificationTests
{
    // Remembers what it was asked to write down.
    public class Received : DispatchProxy
    {
        public readonly List<(Guid UserId, NotificationRequest Request)> All = [];

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (method!.Name != nameof(INotificationInbox.ReceiveAsync)) throw new NotSupportedException(method.Name);
            All.Add(((Guid)args![0]!, (NotificationRequest)args[1]!));
            return Task.FromResult(new NotificationReceipt(true));
        }
    }

    public class Nobody : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args) => throw new NotSupportedException(method!.Name);
    }

    public class Context : DispatchProxy
    {
        public NotificationRequestedEvent Message = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name switch
        {
            "get_Message" => Message,
            "get_CancellationToken" => CancellationToken.None,
            _ => throw new NotSupportedException(method.Name),
        };
    }

    private static async Task<List<(Guid UserId, NotificationRequest Request)>> Receive(string json, bool mail = true)
    {
        var inbox = DispatchProxy.Create<INotificationInbox, Received>();
        var context = DispatchProxy.Create<ConsumeContext<NotificationRequestedEvent>, Context>();
        ((Context)(object)context).Message = JsonSerializer.Deserialize<NotificationRequestedEvent>(json, JsonSerializerOptions.Web)!;
        await new NotificationRequestedConsumer(inbox, new NotificationMail(mail), DispatchProxy.Create<IUserNotifier, Nobody>()).Consume(context);
        return ((Received)(object)inbox).All;
    }

    private static string Message(string rest) => $$"""{"eventId":"e","code":"campaign.invited","recipients":["{{Guid.Empty}}","{{Guid.Empty}}"],"email":true{{rest}}}""";

    [Fact]
    public async Task ARecipientNamedTwice_IsOne()
        => Assert.Single(await Receive(Message("")));

    [Theory]
    [InlineData("", "{}")]
    [InlineData(""","args":null""", "{}")]
    // An empty array of PHP.
    [InlineData(""","args":[]""", "{}")]
    [InlineData(""","args":{"a":{"name":"Лира"}}""", """{"a":{"name":"Лира"}}""")]
    public async Task Args_AreAnObjectAsItCame(string rest, string args)
        => Assert.Equal(args, (await Receive(Message(rest)))[0].Request.Args);

    [Theory]
    [InlineData("/campaigns/1", "/campaigns/1")]
    [InlineData("//evil.example.com", null)]
    [InlineData("/\\\\evil.example.com", null)]
    [InlineData("https://evil.example.com", null)]
    [InlineData("javascript:alert(1)", null)]
    public async Task ALink_IsAPathOfTheSite(string link, string? kept)
        => Assert.Equal(kept, (await Receive(Message($$""","link":"{{link}}" """)))[0].Request.Link);

    [Fact]
    public async Task LettersSwitchedOff_AreNotQueuedForLater()
    {
        Assert.True((await Receive(Message("")))[0].Request.Mail);
        Assert.False((await Receive(Message(""), mail: false))[0].Request.Mail);
    }

    [Theory]
    [InlineData("""{"code":"a.b","recipients":[]}""")]
    [InlineData("""{"eventId":"e","recipients":[]}""")]
    [InlineData("""{"eventId":"e","code":"a.b"}""")]
    public async Task AMessageWithoutWhatItNeeds_IsAFailure(string json)
        => await Assert.ThrowsAsync<InvalidDataException>(() => Receive(json));

    [Fact]
    public void TheKeyOfALetter_IsReadOnlyByUs_AndDoesNotSayWhose()
    {
        var keys = new UnsubscribeKeys("secret");
        var id = Guid.NewGuid();
        var key = keys.For(id);
        Assert.Equal(id, keys.Read(key));
        Assert.Matches("^[A-Za-z0-9_-]{64}$", key);

        Assert.Null(new UnsubscribeKeys("another").Read(key));
        Assert.Null(keys.Read((key[0] == 'A' ? 'B' : 'A') + key[1..]));
        foreach (var wrong in new[] { "", "%", new string('%', 64), key[..^4], key + "AAAA", id.ToString() }) Assert.Null(keys.Read(wrong));
    }

    [Fact]
    public void Settings_AreOnUntilSwitchedOff_EachByItself()
    {
        var settings = new NotificationSettings(Guid.NewGuid());
        settings.Switch("session.moved", site: null, mail: false);
        settings.Switch("chapter.opened", site: false, mail: true);

        var view = NotificationSettingsView.Of(settings);
        Assert.True(view.MailEnabled);
        Assert.Equal(new("session.moved", true, false), view.Kinds.Single(k => k.Code == "session.moved"));
        Assert.Equal(new("session.scheduled", true, true), view.Kinds.Single(k => k.Code == "session.scheduled"));
        // Never mailed, whatever is asked.
        Assert.Equal(new("chapter.opened", false, null), view.Kinds.Single(k => k.Code == "chapter.opened"));

        settings.Switch("chapter.opened", site: true, mail: null);
        settings.Switch("session.moved", site: null, mail: true);
        Assert.All(NotificationSettingsView.Of(settings).Kinds, k => Assert.True(k.Site && k.Mail != false));
    }

    [Fact]
    public void OnlyWhatIsImportant_IsMailed_AndWhatIsNewToUs()
    {
        Assert.Equal(["campaign.invited", "character.approved", "character.rejected", "request.decided", "session.scheduled", "session.moved", "session.cancelled"],
            NotificationKinds.All.Where(NotificationKinds.CanBeMailed));
        Assert.True(NotificationKinds.CanBeMailed("dragon.landed"));
    }

    [Fact]
    public void Requests_AreChecked()
    {
        var read = new MarkAsReadNotificationCommandValidator();
        Assert.True(read.Validate(new MarkAsReadNotificationCommand { NotificationId = Guid.NewGuid() }).IsValid);
        Assert.False(read.Validate(new MarkAsReadNotificationCommand()).IsValid);

        var settings = new SetNotificationSettingsCommandValidator();
        Assert.True(settings.Validate(new SetNotificationSettingsCommand { MailEnabled = false }).IsValid);
        Assert.True(settings.Validate(new SetNotificationSettingsCommand { Kinds = [new() { Code = "quest.done", Site = false }] }).IsValid);
        Assert.False(settings.Validate(new SetNotificationSettingsCommand { Kinds = [new() { Code = "dragon.landed" }] }).IsValid);
    }

    // The gateway reads the one, the open page the other: a name changed here is a field lost there.
    [Fact]
    public void AnItem_OnTheWire()
    {
        var services = new ServiceCollection();
        services.AddLogging().AddAppServices(new ConfigurationBuilder().AddInMemoryCollection([new("Jwt:Secret", new string('x', 32))]).Build());
        var provider = services.BuildServiceProvider();
        var rpc = provider.GetRequiredService<IOptions<RpcServerConfiguration>>().Value.JsonSerializerSettings!;
        var hub = provider.GetRequiredService<IOptions<JsonHubProtocolOptions>>().Value.PayloadSerializerOptions;

        var at = new DateTime(2026, 12, 27, 10, 20, 30, 123, 456, DateTimeKind.Utc);
        var campaign = Guid.NewGuid();
        var item = Notification.Of(Guid.NewGuid(), new NotificationRequest("e", "item.given", """{"item":{"name":"Лира"},"n":2}""", "/campaigns/1", campaign, null, false), at, true, false)
            .ToItem(null);

        foreach (var (options, name) in new (JsonSerializerOptions, Func<string, string>)[] { (rpc, n => n), (hub, JsonNamingPolicy.CamelCase.ConvertName) })
        {
            var json = JsonSerializer.SerializeToElement(item, options);
            Assert.Equal(new[] { "Id", "Kind", "Title", "Content", "IsRead", "CreatedAt", "Actor", "SubjectId", "Args", "Code", "EventArgs", "Link", "CampaignId", "Count" }.Select(name),
                json.EnumerateObject().Select(p => p.Name));
            Assert.Equal(("campaign", "item.given", "/campaigns/1", campaign, 1),
                (json.GetProperty(name("Kind")).GetString(), json.GetProperty(name("Code")).GetString(), json.GetProperty(name("Link")).GetString(), json.GetProperty(name("CampaignId")).GetGuid(), json.GetProperty(name("Count")).GetInt32()));
            Assert.Equal("2026-12-27T10:20:30.123456Z", json.GetProperty(name("CreatedAt")).GetString());
            // An object as the sender wrote it, not a string of one.
            Assert.Equal("Лира", json.GetProperty(name("EventArgs")).GetProperty("item").GetProperty("name").GetString());
            Assert.Equal(JsonValueKind.Null, json.GetProperty(name("Args")).ValueKind);
        }
    }
}
