using Application.Core.Users;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Common;
using Domain.Models.Users;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.FriendRequests.CancelFriendRequest;

public class CancelFriendRequestCommandHandler(IUserData data, IUserNotifier notifier)
    : IRequestHandler<CancelFriendRequestCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(CancelFriendRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var request = await data.FriendRequests.FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken);
        if (request is null || request.SentBy != userId)
            return Refusal.RequestNotFound("Friend request not found");

        return await request.Cancel().BindAsync(r => Save(r, cancellationToken));
    }

    private async Task<Either<Error, Unit>> Save(FriendRequest request, CancellationToken ct)
    {
        await data.ForgetRequest(request.SentBy, request.SentTo, ct);
        await data.SaveChangesAsync(ct);
        await notifier.FriendsChanged(request.SentBy, request.SentTo);
        return Unit.Default;
    }
}
