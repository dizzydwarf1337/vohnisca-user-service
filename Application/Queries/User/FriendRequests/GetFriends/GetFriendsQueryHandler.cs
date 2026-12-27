using Application.Core.Responses;
using Application.Core.Users;
using Application.Interfaces.Data;
using Domain.Models.Play;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.FriendRequests.GetFriends;

public class GetFriendsQueryHandler(IUserData data)
    : IRequestHandler<GetFriendsQuery, Either<Error, PaginationResponse<GetFriendsQuery.Friend>>>
{
    public async Task<Either<Error, PaginationResponse<GetFriendsQuery.Friend>>> Handle(GetFriendsQuery query, CancellationToken cancellationToken)
    {
        var since = Presence.OnlineSince;
        var fresh = DateTime.UtcNow - TableSeat.Stale;
        var search = query.Search?.Trim().ToLower() ?? string.Empty;

        var page = await data.Users.Where(u => u.Id == query.AuthorizeData.UserId).SelectMany(u => u.Friends)
            .Where(f => search == string.Empty || f.UserName.ToLower().Contains(search))
            .Select(f => new
            {
                f.Id, f.UserName, f.ProfilePicturePath, f.LastSeenAt, f.UserSettings.HideOnline, f.UserSettings.HideCampaigns,
                Online = !f.UserSettings.HideOnline && f.LastSeenAt > since,
                Table = data.TableSeats.Where(s => s.UserId == f.Id && s.SeenAt > fresh).OrderByDescending(s => s.SeenAt).Select(s => s.CampaignTitle).FirstOrDefault(),
            })
            .Where(f => !query.OnlyOnline || f.Online)
            .OrderByDescending(f => f.Online).ThenBy(f => f.UserName)
            .ToPageAsync(query.Pagination, cancellationToken);

        return page.Map(f => new GetFriendsQuery.Friend(
            f.Id, f.UserName, f.ProfilePicturePath,
            f.HideOnline ? null : f.LastSeenAt,
            f.Online, f.Online && f.Table is not null,
            f.Online && !f.HideCampaigns ? f.Table : null));
    }
}
