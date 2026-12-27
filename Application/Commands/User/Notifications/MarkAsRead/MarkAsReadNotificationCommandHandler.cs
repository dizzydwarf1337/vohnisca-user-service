using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Notifications.MarkAsRead;

public class MarkAsReadNotificationCommandHandler(IUserData data) : IRequestHandler<MarkAsReadNotificationCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(MarkAsReadNotificationCommand command, CancellationToken cancellationToken)
    {
        var notification = await data.Notifications.FirstOrDefaultAsync(
            n => n.Id == command.NotificationId && n.UserId == command.AuthorizeData.UserId, cancellationToken);
        if (notification is null)
            return Refusal.NotificationNotFound;

        notification.MarkAsRead();
        await data.SaveChangesAsync(cancellationToken);
        return Unit.Default;
    }
}
