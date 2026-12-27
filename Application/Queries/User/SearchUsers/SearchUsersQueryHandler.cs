using Application.Core.Users;
using Application.Interfaces.Data;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.SearchUsers;

// People by a part of their name. The ones who blocked the viewer aren't found; the ones the viewer blocked are, to be let back.
public class SearchUsersQueryHandler(IUserData data) : IRequestHandler<SearchUsersQuery, Either<Error, SearchUsersQuery.Found[]>>
{
    private const int Most = 20;

    public async Task<Either<Error, SearchUsersQuery.Found[]>> Handle(SearchUsersQuery query, CancellationToken cancellationToken)
    {
        var viewer = query.AuthorizeData.UserId;
        var term = query.Search.Trim().ToLower();
        var users = await data.Users.AsNoTracking()
            .Where(u => u.Id != viewer && u.UserSettings.Status == UserStatus.Activated && u.UserName.ToLower().Contains(term)
                && !data.UserBlocks.Any(b => b.BlockerId == u.Id && b.BlockedId == viewer))
            // The name itself, then what begins with it, then the rest.
            .OrderByDescending(u => u.UserName.ToLower() == term)
            .ThenByDescending(u => u.UserName.ToLower().StartsWith(term))
            .ThenBy(u => u.UserName)
            .Take(Most)
            .Select(u => new
            {
                u.Id, u.UserName, u.ProfilePicturePath,
                Open = u.UserSettings.FriendRequests == FriendRequestPolicy.Everyone
                    || u.UserSettings.FriendRequests == FriendRequestPolicy.FriendsOfFriends && u.Friends.Any(f => f.Friends.Any(x => x.Id == viewer)),
            })
            .ToListAsync(cancellationToken);

        var ids = users.Select(u => u.Id).ToList();
        var relations = await data.RelationsOf(viewer, ids, cancellationToken);
        var waiting = await data.FriendRequests
            .Where(r => r.SentTo == viewer && ids.Contains(r.SentBy) && r.Status == FriendRequestStatus.Pending)
            .ToDictionaryAsync(r => r.SentBy, r => r.Id, cancellationToken);
        return users.Select(u => new SearchUsersQuery.Found(u.Id, u.UserName, u.ProfilePicturePath, relations[u.Id],
            relations[u.Id] == UserRelation.None && u.Open, waiting.TryGetValue(u.Id, out var id) ? id : null)).ToArray();
    }
}
