using Application.Core.Users;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Common;
using Domain.Models.Users;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.FriendRequests.SendFriendRequest;

public class SendFriendRequestCommandHandler(IUserData data, IUserNotifier notifier)
    : IRequestHandler<SendFriendRequestCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(SendFriendRequestCommand command, CancellationToken cancellationToken)
    {
        var me = await data.Users.FirstOrDefaultAsync(u => u.Id == command.AuthorizeData.UserId, cancellationToken);
        if (me is null)
            return Refusal.MeNotFound;

        var name = command.UserName.Trim().ToLower();
        var to = await data.Users.FirstOrDefaultAsync(
            u => u.UserName.ToLower() == name && u.UserSettings.Status == UserStatus.Activated, cancellationToken);
        if (to is null)
            return Refusal.UserUnavailable;

        return await Check(me, to, cancellationToken)
            .BindAsync(_ => FriendRequest.Create(me.Id, to.Id))
            .BindAsync(r => Send(r, me, to, cancellationToken));
    }

    private async Task<Either<Error, Unit>> Check(Domain.Models.Users.User me, Domain.Models.Users.User to, CancellationToken ct)
    {
        if (await data.AreFriends(me.Id, to.Id, ct))
            return Refusal.YouAreFriends;
        if (await data.IsBlocked(me.Id, to.Id, ct))
            return Refusal.RequestsClosed;
        if (await data.FriendRequests.AnyAsync(r => r.Status == FriendRequestStatus.Pending
                && (r.SentBy == me.Id && r.SentTo == to.Id || r.SentBy == to.Id && r.SentTo == me.Id), ct))
            return Refusal.RequestExists;

        // To oneself is refused as such (FriendRequest.Create), whatever the policy.
        var open = me.Id == to.Id || to.UserSettings.FriendRequests switch
        {
            FriendRequestPolicy.Everyone => true,
            FriendRequestPolicy.FriendsOfFriends => await data.Users.AnyAsync(u => u.Id == to.Id && u.Friends.Any(f => f.Friends.Any(x => x.Id == me.Id)), ct),
            _ => false,
        };
        return open ? Unit.Default : Refusal.RequestsClosed;
    }

    private async Task<Either<Error, Unit>> Send(FriendRequest request, Domain.Models.Users.User me, Domain.Models.Users.User to, CancellationToken ct)
    {
        data.FriendRequests.Add(request);
        // One sent, withdrawn and sent again is told of once.
        await data.ForgetRequest(me.Id, to.Id, ct);
        var notice = Notices.OfRequest(to, me);
        if (notice is not null) data.Notifications.Add(notice);
        await data.SaveChangesAsync(ct);

        await notifier.FriendsChanged(me.Id, to.Id);
        if (notice is not null) await notifier.Notified(to.Id, notice.ToItem(me));
        return Unit.Default;
    }
}
