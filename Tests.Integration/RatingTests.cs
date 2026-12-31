using Application.Commands.Play.RecordPlayedSession;
using Application.Commands.User.Blocks.BlockUser;
using Application.Commands.User.Settings.UpdateSettings;
using Application.Commands.User.Users.DeleteUserData;
using Application.Commands.User.Users.RateUser;
using Application.Core.Users;
using Application.Queries.User.GetPeople;
using Application.Queries.User.GetUser;
using Application.Queries.User.Me;
using Domain.Models.Play;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;
using Tests.Integration.Infra;

namespace Tests.Integration;

// What people who have played together think of each other: a GM is rated by the players, a player by the GMs.
public class RatingTests : IAsyncLifetime
{
    private readonly World _world = new();
    private Guid _gm, _lira, _borin, _stranger;

    public async Task InitializeAsync()
    {
        await _world.InitializeAsync();
        (_gm, _lira, _borin, _stranger) = (await _world.User("Gm"), await _world.User("Lira"), await _world.User("Borin"), await _world.User("Stranger"));
        await Played(_gm, _lira, _borin);
        // Runs tables too, but not for any of these.
        await Played(_stranger);
    }

    public Task DisposeAsync() => _world.DisposeAsync();

    private Task Played(Guid gm, params Guid[] players)
    {
        var session = Guid.NewGuid();
        return _world.Ok(null, new RecordPlayedSessionCommand
        {
            SessionId = session,
            Seats = players.Append(gm).Select(u => new PlayedSession { SessionId = session, UserId = u, CampaignTitle = "Ferry", AsGm = u == gm }).ToArray(),
        });
    }

    private static RateUserCommand Vote(Guid user, PlayRole? role, int value) => new() { UserId = user, Role = role, Value = value };

    private async Task<UserRating> Rate(Guid voter, Guid user, PlayRole role, int value) => (await _world.Ok(voter, Vote(user, role, value))).Rating;

    private async Task<UserRatings> Seen(Guid viewer, Guid user) => (await _world.Ok(viewer, new GetUserQuery { Id = user })).Ratings;

    [Fact]
    public async Task AVote_IsOne_ChangedAndTakenBack()
    {
        Assert.Equal(new UserRating(1, 0, 1, 1, true), await Rate(_lira, _gm, PlayRole.Gm, 1));
        Assert.Equal(new UserRating(1, 0, 1, 1, true), await Rate(_lira, _gm, PlayRole.Gm, 1));
        Assert.Equal(new UserRating(1, 1, 0, -1, true), await Rate(_borin, _gm, PlayRole.Gm, -1));
        Assert.Equal(new UserRating(0, 2, -2, -1, true), await Rate(_lira, _gm, PlayRole.Gm, -1));
        Assert.Equal(new UserRating(0, 1, -1, 0, true), await Rate(_lira, _gm, PlayRole.Gm, 0));
        Assert.Equal(new UserRating(0, 1, -1, 0, true), await Rate(_lira, _gm, PlayRole.Gm, 0));

        Assert.Equal(new UserRatings(new(0, 1, -1, -1, true), new(0, 0, 0, 0, false)), await Seen(_borin, _gm));
        Assert.Equal(new UserRatings(new(0, 1, -1, 0, false), new(0, 0, 0, 0, false)), await Seen(_stranger, _gm));
        Assert.Equal(new UserRatings(new(0, 1, -1, 0, false), new(0, 0, 0, 0, false)), (await _world.Ok(_gm, new GetMeQuery())).Ratings);
    }

    [Fact]
    public async Task ARole_IsRatedByTheOtherSideOfTheTable()
    {
        Assert.Equal(1, (await Rate(_gm, _lira, PlayRole.Player, 1)).Score);
        // Lira has run nothing for the GM, the GM has not played for her, and players don't rate each other.
        Assert.Equal("community.not-played-together", await _world.No(_gm, Vote(_lira, PlayRole.Gm, 1)));
        Assert.Equal("community.not-played-together", await _world.No(_lira, Vote(_gm, PlayRole.Player, 1)));
        Assert.Equal("community.not-played-together", await _world.No(_lira, Vote(_borin, PlayRole.Player, 1)));
        Assert.Equal("community.not-played-together", await _world.No(_stranger, Vote(_gm, PlayRole.Gm, 1)));

        // The other way round at another table: both roles, each with a vote of its own.
        await Played(_lira, _gm);
        Assert.Equal(-1, (await Rate(_gm, _lira, PlayRole.Gm, -1)).Score);
        Assert.Equal(new UserRatings(new(0, 1, -1, -1, true), new(1, 0, 1, 1, true)), await Seen(_gm, _lira));
    }

    [Fact]
    public async Task AVote_ThatCannotBe_IsRefused()
    {
        Assert.Equal("community.wrong-vote", await _world.No(_lira, Vote(_gm, PlayRole.Gm, 2)));
        Assert.Equal("community.wrong-vote", await _world.No(_lira, Vote(_gm, PlayRole.Gm, -2)));
        Assert.Equal("community.own-not-rated", await _world.No(_gm, Vote(_gm, PlayRole.Gm, 1)));
        Assert.Equal("user.not-found", await _world.No(_lira, Vote(Guid.NewGuid(), PlayRole.Gm, 1)));
        // Left out, a role would be the first of them.
        Assert.Equal("validation.failed", await _world.No(_lira, Vote(_gm, null, 1)));
        Assert.Equal("common.unauthorized", await _world.No(null, Vote(_gm, PlayRole.Gm, 1)));
        Assert.Equal(0, await _world.Data(d => d.UserVotes.CountAsync()));
    }

    [Fact]
    public async Task VotesAtOnce_AreOneVote()
    {
        var made = await Task.WhenAll(Enumerable.Range(0, 24).Select(i => _world.Send(_lira, Vote(_gm, PlayRole.Gm, i % 3 - 1))));
        Assert.All(made, m => Assert.True(m.IsRight));
        Assert.InRange(await _world.Data(d => d.UserVotes.CountAsync()), 0, 1);
        Assert.Equal(new UserRating(1, 0, 1, 1, true), await Rate(_lira, _gm, PlayRole.Gm, 1));
    }

    [Fact]
    public async Task AClosedProfile_ShowsOnlyTheRating_TheViewerMayVoteFor()
    {
        await Rate(_lira, _gm, PlayRole.Gm, 1);
        await _world.Ok(_gm, new UpdateSettingsCommand { IsPrivate = true });
        Assert.Equal(new UserRatings(null, null), await Seen(_stranger, _gm));
        Assert.Equal(new UserRatings(new(1, 0, 1, 0, true), null), await Seen(_borin, _gm));
        Assert.Equal(2, (await Rate(_borin, _gm, PlayRole.Gm, 1)).Score);
        Assert.NotNull((await _world.Ok(_gm, new GetMeQuery())).Ratings.Player);
    }

    // As the profile is seen: the one blocked finds nobody, the one who blocked still does.
    [Fact]
    public async Task ABlock_StopsTheVoteOfTheOneBlocked()
    {
        await Rate(_lira, _gm, PlayRole.Gm, -1);
        await _world.Ok(_gm, new BlockUserCommand { Id = _lira });
        Assert.Equal("user.not-found", await _world.No(_lira, Vote(_gm, PlayRole.Gm, 1)));
        Assert.Equal(new UserRating(0, 1, -1, -1, true), await Rate(_gm, _lira, PlayRole.Player, -1));
        // What was said before it stands.
        Assert.Equal(-1, (await _world.Ok(_gm, new GetMeQuery())).Ratings.Gm!.Score);
    }

    [Fact]
    public async Task ADeletedAccount_TakesItsVotesAlong_AndThoseForIt()
    {
        await Rate(_lira, _gm, PlayRole.Gm, 1);
        await Rate(_gm, _lira, PlayRole.Player, 1);
        await Rate(_borin, _gm, PlayRole.Gm, 1);
        await _world.Ok(null, new DeleteUserDataCommand { UserId = _lira });
        Assert.Equal(new UserRating(1, 0, 1, 1, true), (await Seen(_borin, _gm)).Gm);
        Assert.Equal(1, await _world.Data(d => d.UserVotes.CountAsync()));
        Assert.Equal("user.not-found", await _world.No(_gm, Vote(_lira, PlayRole.Player, 1)));
    }

    [Fact]
    public async Task People_AreNamedAtOnce_WithoutTheDeleted()
    {
        await _world.Ok(_gm, new UpdateSettingsCommand { IsPrivate = true });
        await _world.Ok(null, new DeleteUserDataCommand { UserId = _borin });
        var people = await _world.Ok(_lira, new GetPeopleQuery { Ids = [_gm, _lira, _borin, _gm, Guid.NewGuid()] });
        Assert.Equal(["Gm", "Lira"], people.Select(p => p.UserName).Order());
        Assert.Empty(await _world.Ok(_lira, new GetPeopleQuery { Ids = [] }));
        Assert.Equal("validation.failed", await _world.No(_lira, new GetPeopleQuery { Ids = new Guid[201] }));
        Assert.Equal("validation.failed", await _world.No(_lira, new GetPeopleQuery()));
    }
}
