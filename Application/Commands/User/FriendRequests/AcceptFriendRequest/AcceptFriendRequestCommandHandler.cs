using Application.Core.Users;
using Application.Events;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Common;
using Domain.Models.Users;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.FriendRequests.AcceptFriendRequest;

public class AcceptFriendRequestCommandHandler(IUserData data, IPublishEndpoint publishEndpoint, IUserNotifier notifier)
    : IRequestHandler<AcceptFriendRequestCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(AcceptFriendRequestCommand command, CancellationToken cancellationToken)
    {
        var request = await data.FriendRequests.FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken);
        if (request is null || request.SentTo != command.AuthorizeData.UserId)
            return Refusal.RequestNotFound("Friend request not found");

        return await request.Accept().BindAsync(r => Befriend(r, cancellationToken));
    }

    private async Task<Either<Error, Unit>> Befriend(FriendRequest request, CancellationToken ct)
    {
        var two = await data.Users.Include(u => u.Friends).Where(u => u.Id == request.SentBy || u.Id == request.SentTo).ToListAsync(ct);
        var sender = two.FirstOrDefault(u => u.Id == request.SentBy);
        var me = two.FirstOrDefault(u => u.Id == request.SentTo);
        if (sender is null || me is null)
            return Refusal.FriendNotAdded;

        // Friends already (the other's request was taken first): this one is decided all the same.
        var added = sender.AddFriend(me).IsRight;
        await data.ForgetRequest(sender.Id, me.Id, ct);
        var notice = added ? Notices.OfAcceptance(sender, me) : null;
        if (notice is not null) data.Notifications.Add(notice);
        if (added) await publishEndpoint.Publish(new FriendAddedEvent(sender.Id, me.Id), ct);
        await data.SaveChangesAsync(ct);

        await notifier.FriendsChanged(sender.Id, me.Id);
        if (notice is not null) await notifier.Notified(sender.Id, notice.ToItem(me));
        return Unit.Default;
    }
}
