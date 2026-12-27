using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Common;
using Domain.Models.Users;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.FriendRequests.DeleteFriendRequest;

public class DeleteFriendRequestCommandHandler(IUserData data, IUserNotifier notifier)
    : IRequestHandler<DeleteFriendRequestCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(DeleteFriendRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var request = await data.FriendRequests.FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken);
        if (request is null || request.SentBy != userId && request.SentTo != userId)
            return Refusal.RequestNotFound("Friend request not found");

        return await request.Delete().BindAsync(r => Save(r, cancellationToken));
    }

    private async Task<Either<Error, Unit>> Save(FriendRequest request, CancellationToken ct)
    {
        await data.SaveChangesAsync(ct);
        await notifier.FriendsChanged(request.SentBy, request.SentTo);
        return Unit.Default;
    }
}
