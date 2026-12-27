using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Blocks.UnblockUser;

public class UnblockUserCommandHandler(IUserData data, IUserNotifier notifier) : IRequestHandler<UnblockUserCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(UnblockUserCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        await data.UserBlocks.Where(b => b.BlockerId == userId && b.BlockedId == command.Id).ExecuteDeleteAsync(cancellationToken);
        await notifier.FriendsChanged(userId);
        return Unit.Default;
    }
}
