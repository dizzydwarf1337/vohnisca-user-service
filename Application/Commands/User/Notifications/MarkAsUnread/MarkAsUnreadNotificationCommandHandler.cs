using Domain.Interfaces.Notifications;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Notifications.MarkAsUnread;

public class MarkAsUnreadNotificationCommandHandler : IRequestHandler<MarkAsUnreadNotificationCommand, Either<Error, Unit>>
{
    private readonly INotificationRepository _notificationRepository;
    
    public MarkAsUnreadNotificationCommandHandler(INotificationRepository notificationRepository)
        => _notificationRepository = notificationRepository;
    
    public async Task<Either<Error, Unit>> Handle(MarkAsUnreadNotificationCommand request, CancellationToken cancellationToken)
    {
        if (!await _notificationRepository.MarkUnreadAsync(request.AuthorizeData.UserId, request.NotificationId, cancellationToken))
            return Error.New("Notification not found");
        return Unit.Default;
    }
}
