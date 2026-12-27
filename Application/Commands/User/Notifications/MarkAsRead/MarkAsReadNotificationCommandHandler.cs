using Domain.Interfaces.Notifications;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Notifications.MarkAsRead;

public class MarkAsReadNotificationCommandHandler(INotificationRepository notifications)
    : IRequestHandler<MarkAsReadNotificationCommand, Either<Error, Unit>>
{
    // Somebody else's ids change nothing and aren't told from those that don't exist.
    public async Task<Either<Error, Unit>> Handle(MarkAsReadNotificationCommand request, CancellationToken cancellationToken)
    {
        await notifications.MarkReadAsync(request.AuthorizeData.UserId, request.All ? null : request.Ids,
            request.SeenAt?.ToUniversalTime(), cancellationToken);
        return Unit.Default;
    }
}
