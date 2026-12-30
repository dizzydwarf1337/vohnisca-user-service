using Application.Commands.Admin.Notifications.SendNotification;
using Application.Commands.Play.RecordPlayedSession;
using Application.Commands.Play.SeatTable;
using Application.Commands.User.FriendRequests.AcceptFriendRequest;
using Application.Commands.User.FriendRequests.SendFriendRequest;
using Application.Commands.User.Notifications.MarkAllAsRead;
using Application.Commands.User.Notifications.MarkAsRead;
using Application.Commands.User.Settings.UpdateSettings;
using Application.Commands.User.Users.ChangeUserEmail;
using Application.Commands.User.Users.CreateUserData;
using Application.Commands.User.Users.DeleteUserData;
using Application.Commands.User.Users.UpdateUserData;
using Application.Events;
using Application.Queries.User.FriendRequests.GetFriendRequests;
using Application.Queries.User.FriendRequests.GetFriends;
using Application.Queries.User.GetUser;
using Application.Queries.User.GetUserStats;
using Application.Queries.User.Me;
using Application.Queries.User.Notifications.GetNotifications;
using Application.Queries.User.Settings.GetSettings;
using Domain.Models.Notifications.Enums;
using Domain.Models.Play;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;
using Tests.Integration.Infra;

namespace Tests.Integration;

public class ProfileTests : IAsyncLifetime
{
    private readonly World _world = new();
    public Task InitializeAsync() => _world.InitializeAsync();
    public Task DisposeAsync() => _world.DisposeAsync();

    private async Task Befriend(Guid from, Guid to)
    {
        await _world.Ok(from, new SendFriendRequestCommand { UserName = await _world.Data(d => d.Users.Where(u => u.Id == to).Select(u => u.UserName).SingleAsync()) });
        await _world.Ok(to, new AcceptFriendRequestCommand { Id = (await _world.Ok(to, new GetFriendRequestsQuery { Pagination = new(), OnlyPending = true })).Items.Single().Id });
    }

    private static PlayedSession Played(Guid session, Guid user, Guid campaign, string title, DateTime start, int minutes, bool gm = false, Guid? character = null)
        => new()
        {
            SessionId = session, UserId = user, CampaignId = campaign, CampaignTitle = title, AsGm = gm, CharacterId = character,
            StartedAt = start, EndedAt = start.AddMinutes(minutes), Minutes = minutes, DiceRolled = 10, Twenties = 2, Ones = 1, Fights = 3,
        };

    private Task Record(Guid session, params PlayedSession[] seats)
        => _world.Ok(null, new RecordPlayedSessionCommand { SessionId = session, Seats = seats });

    [Fact]
    public async Task ARegistration_BroughtAgain_IsOneProfile_AndATakenNameGetsAnEnd()
    {
        var first = await _world.User("Lira");
        await _world.Ok(null, new CreateUserDataCommand { UserId = first, UserName = "Lira", UserMail = "again@example.com" });
        Assert.Empty(_world.Published);

        var second = await _world.User("lira");
        var name = await _world.Data(d => d.Users.Where(u => u.Id == second).Select(u => u.UserName).SingleAsync());
        Assert.Equal($"lira-{second.ToString("N")[..4]}", name);
        // The other services have it under the name of the registration.
        Assert.Equal(new UserProfileDataChangedEvent(second, name, "", false), Assert.Single(_world.Published));

        var third = await _world.User(new string('x', 80));
        Assert.Equal(50, (await _world.Ok(third, new GetMeQuery())).UserName.Length);
    }

    [Fact]
    public async Task TheName_IsTheirsWhateverItsCase()
    {
        var (lira, _) = (await _world.User("Lira"), await _world.User("Borin"));
        UpdateUserDataCommand Named(string name) => new() { UserData = new() { UserName = name, Bio = new string('b', 1000) } };
        Assert.Equal("user.name-taken", await _world.No(lira, Named("BORIN")));
        await _world.Ok(lira, Named("lira"));
        Assert.Equal(("lira", 1000), ((await _world.Ok(lira, new GetMeQuery())).UserName, (await _world.Ok(lira, new GetMeQuery())).Bio.Length));
    }

    [Theory]
    [InlineData("images/human_e_male/barbarian_human_e_male_good.jpg", true)]
    [InlineData("images/items/magic_items/cloak_of_elvenkind.jpg", true)]
    [InlineData("images/scenes/forest/ancient_grove.png", true)]
    [InlineData("avatars/someone.jpg", false)]
    public async Task APictureOfTheLibrary_BecomesTheirs_WhateverItsFolder(string key, bool taken)
    {
        const string bucket = "https://media.example.test/";
        Environment.SetEnvironmentVariable("R2_PUBLIC_BASE_URL", bucket);
        var lira = await _world.User("Lira");
        var command = new UpdateUserDataCommand { UserData = new() { UserName = "Lira", LibraryImageUrl = bucket + key } };
        if (taken) await _world.Ok(lira, command);
        else await _world.No(lira, command);
        Assert.Equal(taken, (await _world.Ok(lira, new GetMeQuery())).ProfilePicturePath == bucket + key);
    }

    [Fact]
    public async Task TheSettings_ChangeOneByOne()
    {
        var lira = await _world.User("Lira");
        int[] leads = [];
        async Task<GetSettingsQuery.Result> Settings() => await _world.Ok(lira, new GetSettingsQuery()) with { ReminderLeads = leads };
        Assert.Equal(new GetSettingsQuery.Result(false, false, false, false, FriendRequestPolicy.Everyone, true, true, null, null, true, true, true, leads), await Settings());
        await _world.Ok(lira, new UpdateSettingsCommand { HideStats = true });
        Assert.Empty(_world.Published);
        await _world.Ok(lira, new UpdateSettingsCommand { IsPrivate = true, NotifyFriendAccepted = false });
        Assert.Equal(new GetSettingsQuery.Result(true, false, false, true, FriendRequestPolicy.Everyone, true, false, null, null, true, true, true, leads), await Settings());
        // The other services keep whether it is private.
        Assert.True(Assert.IsType<UserProfileDataChangedEvent>(Assert.Single(_world.Published)).IsPrivate);
        Assert.Equal("validation.failed", await _world.No(lira, new UpdateSettingsCommand { FriendRequests = (FriendRequestPolicy)9 }));
        Assert.Equal("common.unauthorized", await _world.No(null, new GetSettingsQuery()));
    }

    [Fact]
    public async Task APrivateProfile_IsANameAndAPicture_ToAStranger()
    {
        var (lira, borin) = (await _world.User("Lira"), await _world.User("Borin"));
        await _world.Ok(lira, new UpdateUserDataCommand { UserData = new() { UserName = "Lira", Bio = "A bard", IsPrivate = true } });
        var closed = await _world.Ok(borin, new GetUserQuery { Id = lira });
        Assert.Equal(("Lira", "", true, false, false), (closed.UserName, closed.Bio, closed.IsClosed, closed.StatsVisible, closed.IsFriends));
        Assert.Equal("user.private", await _world.No(borin, new GetUserStatsQuery { Id = lira }));

        await Befriend(borin, lira);
        var open = await _world.Ok(borin, new GetUserQuery { Id = lira });
        Assert.Equal(("A bard", false, true), (open.Bio, open.IsClosed, open.StatsVisible));
        await _world.Ok(borin, new GetUserStatsQuery { Id = lira });

        await _world.Ok(lira, new UpdateSettingsCommand { HideStats = true });
        Assert.Equal("user.stats-hidden", await _world.No(borin, new GetUserStatsQuery { Id = lira }));
        await _world.Ok(lira, new GetUserStatsQuery { Id = lira });
    }

    [Fact]
    public async Task TheStatistics_AreSumsOfTheSessions_EachCountedOnce()
    {
        var (lira, borin) = (await _world.User("Lira"), await _world.User("Borin"));
        var empty = await _world.Ok(lira, new GetUserStatsQuery { Id = lira });
        Assert.Equal((0, 12, 0), (empty.Sessions, empty.Months.Length, empty.Campaigns!.Length));

        var (ferry, keep, bard) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var now = DateTime.UtcNow;
        var month = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await _world.Ok(null, new SeatTableCommand { SessionId = a, CampaignTitle = "Ferry", UserIds = [lira, borin] });
        await Record(a, Played(a, lira, ferry, "Ferry", month, 120, character: bard), Played(a, borin, ferry, "Ferry", month, 120, gm: true));
        await Record(a, Played(a, lira, ferry, "Ferry", month, 999));
        await Record(b, Played(b, lira, ferry, "The Ferry", month.AddMinutes(125), 60, character: bard));
        await Record(c, Played(c, lira, keep, "Keep", month.AddMonths(-13), 30, gm: true));

        var stats = await _world.Ok(borin, new GetUserStatsQuery { Id = lira });
        Assert.Equal((3, 1, 2, 210, 2, 1), (stats.Sessions, stats.SessionsAsGm, stats.SessionsAsPlayer, stats.Minutes, stats.CampaignsPlayed, stats.CharactersPlayed));
        Assert.Equal((30, 6, 3, 9), (stats.DiceRolled, stats.Twenties, stats.Ones, stats.Fights));
        Assert.Equal(new GetUserStatsQuery.Month(month.Year, month.Month, 2, 180), stats.Months[^1]);
        Assert.Equal(2, stats.Months.Sum(m => m.Sessions));
        Assert.Equal([("The Ferry", 2, 180), ("Keep", 1, 30)], stats.Campaigns!.Select(x => (x.Title, x.Sessions, x.Minutes)).OrderByDescending(x => x.Item2));

        // Word that the table lives, late: it is over.
        await _world.Ok(null, new SeatTableCommand { SessionId = a, CampaignTitle = "Ferry", UserIds = [lira] });
        Assert.Equal(0, await _world.Data(d => d.TableSeats.CountAsync()));

        await _world.Ok(lira, new UpdateSettingsCommand { HideCampaigns = true });
        Assert.Null((await _world.Ok(borin, new GetUserStatsQuery { Id = lira })).Campaigns);
        Assert.NotNull((await _world.Ok(lira, new GetUserStatsQuery { Id = lira })).Campaigns);
    }

    [Fact]
    public async Task ATable_HoldsWhoSitsAtItNow()
    {
        var session = Guid.NewGuid();
        var (one, two, three) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await _world.Ok(null, new SeatTableCommand { SessionId = session, CampaignTitle = "Ferry", UserIds = [one, two] });
        await _world.Ok(null, new SeatTableCommand { SessionId = session, CampaignTitle = "Ferry", UserIds = [two, three] });
        Assert.Equal(new[] { two, three }.Order(), (await _world.Data(d => d.TableSeats.Select(s => s.UserId).ToListAsync())).Order());
    }

    [Fact]
    public async Task TheNotifications_AreRead_OneOrAll()
    {
        var (lira, borin) = (await _world.User("Lira"), await _world.User("Borin"));
        SendNotificationCommand Welcome() => new() { IsSystemRequest = true, UserId = lira, Kind = NotificationKind.Welcome, Title = "Welcome", Content = "Come in" };
        await _world.Ok(null, Welcome());
        await _world.Ok(null, Welcome());
        await _world.Ok(borin, new SendFriendRequestCommand { UserName = "Lira" });
        Assert.Equal(2, (await _world.Ok(lira, new GetMeQuery())).UnreadNotifications);

        var items = (await _world.Ok(lira, new GetNotificationsQuery { Pagination = new() })).Items;
        Assert.Equal([NotificationKind.FriendRequest, NotificationKind.Welcome], items.Select(i => i.Kind));
        Assert.Equal("notification.not-found", await _world.No(borin, new MarkAsReadNotificationCommand { NotificationId = items[0].Id }));
        await _world.Ok(lira, new MarkAsReadNotificationCommand { NotificationId = items[0].Id });
        Assert.Equal(1, (await _world.Ok(lira, new GetMeQuery())).UnreadNotifications);
        await _world.Ok(lira, new MarkAllNotificationsAsReadCommand());
        Assert.False((await _world.Ok(lira, new GetMeQuery())).HasUnreadNotifications);
    }

    // The check was tied to a response no request has, and was never made.
    [Fact]
    public async Task AnAdminsCommand_IsForAnAdmin()
    {
        var lira = await _world.User("Lira");
        var command = new SendNotificationCommand { UserId = lira, Title = "Maintenance", Content = "Back at noon" };
        Assert.Equal("common.unauthorized", await _world.No(null, command));
        Assert.Equal("common.forbidden", await _world.No(lira, command));
        Assert.True((await _world.Send(lira, command, "super_admin")).IsRight);
    }

    [Fact]
    public async Task ADeletedAccount_LeavesNothingOfThePerson()
    {
        var (lira, borin, last) = (await _world.User("Lira"), await _world.User("Borin"), await _world.User("Last"));
        await Befriend(lira, borin);
        await _world.Ok(last, new SendFriendRequestCommand { UserName = "Lira" });
        var session = Guid.NewGuid();
        await Record(session, Played(session, lira, Guid.NewGuid(), "Ferry", DateTime.UtcNow, 10));

        foreach (var id in new[] { lira, lira, last }) await _world.Ok(null, new DeleteUserDataCommand { UserId = id });

        Assert.Empty((await _world.Ok(borin, new GetFriendsQuery { Pagination = new() })).Items);
        Assert.Equal("user.not-found", await _world.No(borin, new GetUserQuery { Id = lira }));
        var left = await _world.Data(d => d.Users.AsNoTracking().SingleAsync(u => u.Id == lira));
        Assert.Equal((UserStatus.Deleted, $"deleted-{lira.ToString("N")[..12]}"), (left.UserSettings.Status, left.UserName));
        Assert.DoesNotContain("example.com", left.Email);
        Assert.Equal((0, 0), (await _world.Data(d => d.PlayedSessions.CountAsync()), await _world.Data(d => d.FriendRequests.CountAsync())));
        Assert.Equal(new FriendRemovedEvent(lira, borin), Assert.Single(_world.Published.OfType<FriendRemovedEvent>()));
        Assert.Contains(new UserProfileDataChangedEvent(lira, left.UserName, "", true), _world.Published);
        // The name is free again.
        Assert.Equal("Lira", (await _world.Ok(await _world.User("Lira"), new GetMeQuery())).UserName);
    }

    [Fact]
    public async Task AConfirmedAddress_IsTheProfiles()
    {
        var lira = await _world.User("Lira");
        await _world.Ok(null, new ChangeUserEmailCommand { UserId = lira, UserMail = "new@example.com" });
        await _world.Ok(null, new ChangeUserEmailCommand { UserId = lira, UserMail = "new@example.com" });
        Assert.Equal("new@example.com", (await _world.Ok(lira, new GetMeQuery())).Email);
    }
}
