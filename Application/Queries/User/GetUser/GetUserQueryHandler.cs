using Application.Core.Users;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.GetUser;

public class GetUserQueryHandler(IUserData data) : IRequestHandler<GetUserQuery, Either<Error, GetUserQuery.User>>
{
    public async Task<Either<Error, GetUserQuery.User>> Handle(GetUserQuery query, CancellationToken cancellationToken)
    {
        var viewer = query.AuthorizeData.UserId;
        var user = await data.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == query.Id && u.UserSettings.Status == UserStatus.Activated, cancellationToken);
        // The one blocked sees nobody there; the one who blocked sees whom to let back.
        if (user is null || await data.UserBlocks.AnyAsync(b => b.BlockerId == user.Id && b.BlockedId == viewer, cancellationToken))
            return Refusal.UserNotFound;

        var relation = (await data.RelationsOf(viewer, [user.Id], cancellationToken))[user.Id];
        var close = relation is UserRelation.Self or UserRelation.Friend;
        var closed = user.UserSettings.IsPrivate && !close;
        var policy = user.UserSettings.FriendRequests;
        var canRequest = relation == UserRelation.None && (policy == FriendRequestPolicy.Everyone
            || policy == FriendRequestPolicy.FriendsOfFriends
                && await data.Users.AnyAsync(u => u.Id == user.Id && u.Friends.Any(f => f.Friends.Any(x => x.Id == viewer)), cancellationToken));
        var requestId = relation is UserRelation.RequestSent or UserRelation.RequestReceived
            ? await data.FriendRequests
                .Where(r => r.Status == FriendRequestStatus.Pending && (r.SentBy == viewer && r.SentTo == user.Id || r.SentBy == user.Id && r.SentTo == viewer))
                .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(cancellationToken)
            : null;

        var ratings = await data.RatingsOf(user.Id, viewer, cancellationToken);
        UserRating? Shown(UserRating? rating) => closed && rating is not { CanVote: true } ? null : rating;

        return new GetUserQuery.User(
            user.Id, user.UserName, closed ? string.Empty : user.Bio, user.ProfilePicturePath, user.CreatedAt,
            relation == UserRelation.Friend, closed, relation, requestId, canRequest,
            StatsVisible: relation == UserRelation.Self || !closed && !user.UserSettings.HideStats,
            // When a person is here is for their friends.
            IsOnline: close && Presence.IsOnline(user),
            LastSeen: close ? Presence.LastSeen(user) : null,
            Ratings: new UserRatings(Shown(ratings.Gm), Shown(ratings.Player)));
    }
}
