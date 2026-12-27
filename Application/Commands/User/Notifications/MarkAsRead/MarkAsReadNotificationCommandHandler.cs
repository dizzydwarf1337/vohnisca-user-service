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
        // One statement: an event may fold into it or a letter take it meanwhile (INotificationInbox).
        var read = await data.Notifications
            .Where(n => n.Id == command.NotificationId && n.UserId == command.AuthorizeData.UserId && n.OnSite)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, n => n.ReadAt ?? DateTime.UtcNow)
                .SetProperty(n => n.MailDueAt, (DateTime?)null), cancellationToken);
        if (read == 0)
            return Refusal.NotificationNotFound;
        return Unit.Default;
    }
}
