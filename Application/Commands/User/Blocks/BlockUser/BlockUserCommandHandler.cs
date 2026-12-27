using Application.Core.Users;
using Application.Events;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Common;
using Domain.Models.Users;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Blocks.BlockUser;

// A friend stops being one, and what waits between the two is withdrawn. The blocked one isn't told.
public class BlockUserCommandHandler(IUserData data, IPublishEndpoint publishEndpoint, IUserNotifier notifier)
    : IRequestHandler<BlockUserCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(BlockUserCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        if (userId == command.Id)
            return Refusal.BlockYourself;

        var two = await data.Users.Include(u => u.Friends).Where(u => u.Id == userId || u.Id == command.Id).ToListAsync(cancellationToken);
        var user = two.FirstOrDefault(u => u.Id == userId);
        var other = two.FirstOrDefault(u => u.Id == command.Id);
        if (user is null || other is null)
            return Refusal.UserNotFound;
        if (await data.UserBlocks.AnyAsync(b => b.BlockerId == userId && b.BlockedId == other.Id, cancellationToken))
            return Unit.Default;

        data.UserBlocks.Add(new UserBlock { BlockerId = userId, BlockedId = other.Id });
        if (user.RemoveFriend(other).IsRight)
            await publishEndpoint.Publish(new FriendRemovedEvent(user.Id, other.Id), cancellationToken);
        var waiting = await data.FriendRequests
            .Where(r => r.Status == FriendRequestStatus.Pending
                && (r.SentBy == userId && r.SentTo == other.Id || r.SentBy == other.Id && r.SentTo == userId))
            .ToListAsync(cancellationToken);
        foreach (var request in waiting) request.Cancel();
        await data.ForgetRequest(userId, other.Id, cancellationToken);
        await data.ForgetRequest(other.Id, userId, cancellationToken);
        await data.SaveChangesAsync(cancellationToken);

        await notifier.FriendsChanged(userId, other.Id);
        return Unit.Default;
    }
}
