using Application.Commands.Play.SeatTable;
using Application.Commands.User.Blocks.BlockUser;
using Application.Commands.User.Blocks.UnblockUser;
using Application.Commands.User.FriendRequests.AcceptFriendRequest;
using Application.Commands.User.FriendRequests.CancelFriendRequest;
using Application.Commands.User.FriendRequests.RejectFriendRequest;
using Application.Commands.User.FriendRequests.SendFriendRequest;
using Application.Commands.User.Friends.DeleteFriend;
using Application.Commands.User.Settings.UpdateSettings;
using Application.Events;
using Application.Queries.User.FriendRequests.GetFriendRequests;
using Application.Queries.User.FriendRequests.GetFriends;
using Application.Queries.User.FriendRequests.GetSentFriendRequests;
using Application.Queries.User.GetBlockedUsers;
using Application.Queries.User.GetUser;
using Application.Queries.User.Me;
using Application.Queries.User.Notifications.GetNotifications;
using Application.Queries.User.SearchUsers;
using Domain.Models.Notifications.Enums;
using Domain.Models.Users.Enums;
using Tests.Integration.Infra;

namespace Tests.Integration;

public class FriendsTests : IAsyncLifetime
{
    private readonly World _world = new();
    public Task InitializeAsync() => _world.InitializeAsync();
    public Task DisposeAsync() => _world.DisposeAsync();

    private async Task Befriend(Guid from, Guid to, string toName)
    {
        await _world.Ok(from, new SendFriendRequestCommand { UserName = toName });
        var request = (await _world.Ok(to, new GetFriendRequestsQuery { Pagination = new(), OnlyPending = true })).Items.Single(r => r.UserId == from);
        await _world.Ok(to, new AcceptFriendRequestCommand { Id = request.Id });
    }

    private Task<GetUserQuery.User> Look(Guid viewer, Guid at) => _world.Ok(viewer, new GetUserQuery { Id = at });

    [Fact]
    public async Task ARequest_IsTold_Accepted_AndMakesFriendsOnBothSides()
    {
        var (lira, borin) = (await _world.User("Lira"), await _world.User("Borin"));

        await _world.Ok(lira, new SendFriendRequestCommand { UserName = " borin " });
        Assert.Contains((borin, "notified FriendRequest"), _world.Told);
        Assert.Equal("friend-request.already-exists", await _world.No(borin, new SendFriendRequestCommand { UserName = "Lira" }));
        Assert.Equal(1, (await _world.Ok(borin, new GetMeQuery())).PendingRequests);
        Assert.Equal((UserRelation.RequestSent, false), ((await Look(lira, borin)).Relation, (await Look(lira, borin)).CanRequest));

        var request = Assert.Single((await _world.Ok(borin, new GetFriendRequestsQuery { Pagination = new() })).Items);
        Assert.Equal((lira, "Lira"), (request.UserId, request.UserName));
        Assert.Equal(request.Id, (await Look(borin, lira)).RequestId);
        // Only the one it was sent to decides it.
        Assert.Equal("friend-request.not-found", await _world.No(lira, new AcceptFriendRequestCommand { Id = request.Id }));
        await _world.Ok(borin, new AcceptFriendRequestCommand { Id = request.Id });

        Assert.Single(_world.Published.OfType<FriendAddedEvent>());
        foreach (var (me, other) in new[] { (lira, borin), (borin, lira) })
        {
            Assert.Equal(other, Assert.Single((await _world.Ok(me, new GetFriendsQuery { Pagination = new() })).Items).Id);
            Assert.True((await Look(me, other)).IsFriends);
        }
        // The request is answered: its notification asks for nothing any more, and the sender is told.
        Assert.Empty((await _world.Ok(borin, new GetNotificationsQuery { Pagination = new() })).Items);
        var told = Assert.Single((await _world.Ok(lira, new GetNotificationsQuery { Pagination = new() })).Items);
        Assert.Equal((NotificationKind.FriendAccepted, borin, false), (told.Kind, told.Actor!.Id, told.IsRead));
        Assert.Equal("friend.already-friends", await _world.No(lira, new SendFriendRequestCommand { UserName = "Borin" }));

        await _world.Ok(borin, new DeleteFriendCommand { Id = lira });
        Assert.Empty((await _world.Ok(lira, new GetFriendsQuery { Pagination = new() })).Items);
        Assert.Single(_world.Published.OfType<FriendRemovedEvent>());
    }

    [Fact]
    public async Task ARequestWithdrawnOrRejected_CanBeSentAgain()
    {
        var (lira, borin) = (await _world.User("Lira"), await _world.User("Borin"));
        await _world.Ok(lira, new SendFriendRequestCommand { UserName = "Borin" });
        var sent = (await _world.Ok(lira, new GetSentFriendRequestsQuery { Pagination = new(), OnlyPending = true })).Items.Single();
        Assert.Equal("friend-request.not-found", await _world.No(borin, new CancelFriendRequestCommand { Id = sent.Id }));
        await _world.Ok(lira, new CancelFriendRequestCommand { Id = sent.Id });

        await _world.Ok(lira, new SendFriendRequestCommand { UserName = "Borin" });
        var again = (await _world.Ok(borin, new GetFriendRequestsQuery { Pagination = new(), OnlyPending = true })).Items.Single();
        await _world.Ok(borin, new RejectFriendRequestCommand { Id = again.Id });
        Assert.Equal("friend-request.already-decided", await _world.No(borin, new RejectFriendRequestCommand { Id = again.Id }));

        Assert.Empty((await _world.Ok(lira, new GetSentFriendRequestsQuery { Pagination = new(), OnlyPending = true })).Items);
        Assert.Empty((await _world.Ok(borin, new GetNotificationsQuery { Pagination = new() })).Items);
        Assert.Equal("friend-request.to-yourself", await _world.No(lira, new SendFriendRequestCommand { UserName = "Lira" }));
        Assert.Equal("user.unavailable", await _world.No(lira, new SendFriendRequestCommand { UserName = "Nobody" }));
    }

    // Skip(Page - 1) gave the second page all of the first but one.
    [Fact]
    public async Task TheRequests_ComeInPages_TheLatestFirst()
    {
        var me = await _world.User("Me");
        for (var i = 0; i < 5; i++) await _world.Ok(await _world.User($"Friend{i}"), new SendFriendRequestCommand { UserName = "Me" });

        var pages = new List<string>();
        for (var page = 1; page <= 3; page++)
        {
            var got = await _world.Ok(me, new GetFriendRequestsQuery { Pagination = new() { Page = page, PageSize = 2 } });
            Assert.Equal((3, page < 3), (got.PagesCount, got.HasNextPage));
            pages.AddRange(got.Items.Select(r => r.UserName));
        }
        Assert.Equal(["Friend4", "Friend3", "Friend2", "Friend1", "Friend0"], pages);
        Assert.Equal("validation.failed", await _world.No(me, new GetFriendRequestsQuery { Pagination = new() { PageSize = 101 } }));
    }

    [Fact]
    public async Task Friends_TheOnesHereFirst_AndWhatTheyHideStaysHidden()
    {
        var me = await _world.User("Me");
        var ids = new Dictionary<string, Guid>();
        foreach (var name in new[] { "Away", "Hidden", "Here", "Table", "Secret" })
        {
            ids[name] = await _world.User(name);
            await Befriend(me, ids[name], name);
        }
        foreach (var name in ids.Keys) await _world.Seen(ids[name], DateTime.UtcNow.AddHours(name == "Away" ? -2 : 0));
        await _world.Ok(ids["Hidden"], new UpdateSettingsCommand { HideOnline = true });
        await _world.Ok(ids["Secret"], new UpdateSettingsCommand { HideCampaigns = true });
        await _world.Ok(null, new SeatTableCommand { SessionId = Guid.NewGuid(), CampaignTitle = "The Ferry", UserIds = [ids["Table"], ids["Secret"], ids["Hidden"]] });

        var friends = (await _world.Ok(me, new GetFriendsQuery { Pagination = new() })).Items;
        Assert.Equal(["Here", "Secret", "Table", "Away", "Hidden"], friends.Select(f => f.UserName));
        Assert.Equal([(true, false, null), (true, true, null), (true, true, "The Ferry"), (false, false, null), (false, false, null)],
            friends.Select(f => (f.IsOnline, f.IsAtTable, f.Table)));
        Assert.NotNull(friends[3].LastSeen);
        Assert.Null(friends[4].LastSeen);

        Assert.Equal(3, (await _world.Ok(me, new GetFriendsQuery { Pagination = new(), OnlyOnline = true })).Items.Length);
        Assert.Equal("Secret", Assert.Single((await _world.Ok(me, new GetFriendsQuery { Pagination = new(), Search = "ecr" })).Items).UserName);
        var counts = await _world.Ok(me, new GetMeQuery());
        Assert.Equal((5, 3), (counts.Friends, counts.FriendsOnline));
    }

    [Fact]
    public async Task ABlock_EndsTheFriendship_AndClosesTheDoor()
    {
        var (lira, borin) = (await _world.User("Lira"), await _world.User("Borin"));
        await Befriend(lira, borin, "Borin");

        Assert.Equal("user.block-yourself", await _world.No(lira, new BlockUserCommand { Id = lira }));
        await _world.Ok(lira, new BlockUserCommand { Id = borin });
        await _world.Ok(lira, new BlockUserCommand { Id = borin });

        Assert.Single(_world.Published.OfType<FriendRemovedEvent>());
        Assert.Empty((await _world.Ok(borin, new GetFriendsQuery { Pagination = new() })).Items);
        Assert.Equal("friend-request.closed", await _world.No(borin, new SendFriendRequestCommand { UserName = "Lira" }));
        Assert.Equal("friend-request.closed", await _world.No(lira, new SendFriendRequestCommand { UserName = "Borin" }));
        // The one blocked finds nobody; the one who blocked finds whom to let back.
        Assert.Equal("user.not-found", await _world.No(borin, new GetUserQuery { Id = lira }));
        Assert.Empty(await _world.Ok(borin, new SearchUsersQuery { Search = "lir" }));
        Assert.Equal(UserRelation.Blocked, (await Look(lira, borin)).Relation);
        Assert.Equal(borin, Assert.Single(await _world.Ok(lira, new GetBlockedUsersQuery())).Id);

        await _world.Ok(lira, new UnblockUserCommand { Id = borin });
        await _world.Ok(borin, new SendFriendRequestCommand { UserName = "Lira" });
        // A block withdraws what waits.
        await _world.Ok(lira, new BlockUserCommand { Id = borin });
        Assert.Empty((await _world.Ok(lira, new GetFriendRequestsQuery { Pagination = new() })).Items);
        Assert.Equal(0, (await _world.Ok(lira, new GetMeQuery())).PendingRequests);
    }

    [Fact]
    public async Task WhoMaySendARequest_IsTheUsersToSay()
    {
        var (lira, borin, common) = (await _world.User("Lira"), await _world.User("Borin"), await _world.User("Common"));
        await _world.Ok(borin, new UpdateSettingsCommand { FriendRequests = FriendRequestPolicy.FriendsOfFriends, NotifyFriendRequests = false });
        Assert.Equal("friend-request.closed", await _world.No(lira, new SendFriendRequestCommand { UserName = "Borin" }));
        Assert.False(Assert.Single(await _world.Ok(lira, new SearchUsersQuery { Search = "Borin" })).CanRequest);

        await Befriend(common, lira, "Lira");
        await Befriend(borin, common, "Common");
        Assert.True((await Look(lira, borin)).CanRequest);
        Assert.True(Assert.Single(await _world.Ok(lira, new SearchUsersQuery { Search = "Borin" })).CanRequest);
        await _world.Ok(lira, new SendFriendRequestCommand { UserName = "Borin" });
        Assert.DoesNotContain((borin, "notified FriendRequest"), _world.Told);

        await _world.Ok(common, new UpdateSettingsCommand { FriendRequests = FriendRequestPolicy.Nobody });
        Assert.Equal("friend-request.closed", await _world.No(await _world.User("Other"), new SendFriendRequestCommand { UserName = "Common" }));
    }

    [Fact]
    public async Task TheSearch_FindsByAPartOfTheName_TheClosestFirst()
    {
        var me = await _world.User("Me");
        foreach (var name in new[] { "Old_Lira", "Lirael", "lira", "Borin", "100%" }) await _world.User(name);
        var found = await _world.Ok(me, new SearchUsersQuery { Search = "LIRA" });
        Assert.Equal(["lira", "Lirael", "Old_Lira"], found.Select(f => f.UserName));
        // What means anything to LIKE is a letter here.
        Assert.Equal("100%", Assert.Single(await _world.Ok(me, new SearchUsersQuery { Search = "%" })).UserName);
        Assert.Equal("Old_Lira", Assert.Single(await _world.Ok(me, new SearchUsersQuery { Search = "_" })).UserName);
        Assert.Empty(await _world.Ok(me, new SearchUsersQuery { Search = "me" }));
    }
}
