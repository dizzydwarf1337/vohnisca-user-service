using Application.Events;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Friends.DeleteFriend;

public class DeleteFriendCommandHandler(IUserData data, IPublishEndpoint publishEndpoint, IUserNotifier notifier)
    : IRequestHandler<DeleteFriendCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(DeleteFriendCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var two = await data.Users.Include(u => u.Friends).Where(u => u.Id == userId || u.Id == command.Id).ToListAsync(cancellationToken);
        var user = two.FirstOrDefault(u => u.Id == userId);
        if (user is null)
            return Refusal.UserNotFound;
        var friend = two.FirstOrDefault(u => u.Id == command.Id);
        if (friend is null)
            return Refusal.FriendNotFound;

        return await user.RemoveFriend(friend).BindAsync(async _ =>
        {
            await publishEndpoint.Publish(new FriendRemovedEvent(user.Id, friend.Id), cancellationToken);
            await data.SaveChangesAsync(cancellationToken);
            await notifier.FriendsChanged(user.Id, friend.Id);
            return Prelude.Right<Error, Unit>(Unit.Default);
        });
    }
}
