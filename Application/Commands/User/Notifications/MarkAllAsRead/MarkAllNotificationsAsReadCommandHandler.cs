using Application.Interfaces.Data;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Notifications.MarkAllAsRead;

public class MarkAllNotificationsAsReadCommandHandler(IUserData data)
    : IRequestHandler<MarkAllNotificationsAsReadCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(MarkAllNotificationsAsReadCommand command, CancellationToken cancellationToken)
    {
        await data.Notifications.Where(n => n.UserId == command.AuthorizeData.UserId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, DateTime.UtcNow), cancellationToken);
        return Unit.Default;
    }
}
