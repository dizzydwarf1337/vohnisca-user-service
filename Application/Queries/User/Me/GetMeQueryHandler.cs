using Application.Core.Users;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Me;

public class GetMeQueryHandler(IUserData data) : IRequestHandler<GetMeQuery, Either<Error, GetMeQuery.Result>>
{
    public async Task<Either<Error, GetMeQuery.Result>> Handle(GetMeQuery query, CancellationToken cancellationToken)
    {
        var id = query.AuthorizeData.UserId;
        await data.Users.Where(u => u.Id == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSeenAt, DateTime.UtcNow), cancellationToken);

        var since = Presence.OnlineSince;
        var me = await data.Users.AsNoTracking().Where(u => u.Id == id).Select(u => new
        {
            u.UserName, u.Email, u.Bio, u.ProfilePicturePath, u.CreatedAt, u.UserSettings.IsPrivate,
            Friends = u.Friends.Count,
            Online = u.Friends.Count(f => !f.UserSettings.HideOnline && f.LastSeenAt > since),
            Requests = u.ReceivedFriendRequests.Count(r => r.Status == FriendRequestStatus.Pending),
            Notifications = u.Notifications.Count(n => !n.IsRead && n.OnSite),
            Messages = data.Messages.Count(m => m.Chat.Participants.Any(p => p.Id == id) && m.SenderId != id && !m.IsDeleted
                && m.ReadStatuses.All(r => r.UserId != id)),
        }).FirstOrDefaultAsync(cancellationToken);
        if (me is null)
            return Refusal.MeNotFound;

        return new GetMeQuery.Result(id, me.UserName, me.Email, me.Bio, me.ProfilePicturePath, me.CreatedAt, me.IsPrivate,
            me.Notifications > 0, me.Messages > 0, me.Online, me.Friends, me.Requests, me.Notifications, me.Messages,
            await data.RatingsOf(id, id, cancellationToken));
    }
}
