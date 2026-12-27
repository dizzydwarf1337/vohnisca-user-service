using Application.Core.Users;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Models.Notifications;
using Domain.Models.Notifications.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Admin.Notifications.SendNotification;

public class SendNotificationCommandHandler(IUserData data, IUserNotifier notifier)
    : IRequestHandler<SendNotificationCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(SendNotificationCommand command, CancellationToken cancellationToken)
    {
        if (command.UserId is { } id && !await data.Users.AnyAsync(u => u.Id == id, cancellationToken))
            return Error.New("User not found");
        // There is one welcome, whatever number of times the bus brings the registration.
        if (command.Kind == NotificationKind.Welcome
            && await data.Notifications.AnyAsync(n => n.UserId == command.UserId && n.Kind == NotificationKind.Welcome, cancellationToken))
            return Unit.Default;

        return await Notification.Create(command.UserId, command.Title, command.Content, command.Type, command.Kind)
            .BindAsync(n => Send(n, cancellationToken));
    }

    private async Task<Either<Error, Unit>> Send(Notification notification, CancellationToken ct)
    {
        data.Notifications.Add(notification);
        await data.SaveChangesAsync(ct);
        if (notification.UserId is { } userId) await notifier.Notified(userId, notification.ToItem(null));
        return Unit.Default;
    }
}
