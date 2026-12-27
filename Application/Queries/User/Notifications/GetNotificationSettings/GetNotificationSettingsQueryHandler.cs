using Application.Core.Notifications;
using Domain.Interfaces.Notifications;
using LanguageExt;
using LanguageExt.Common;
using MediatR;

namespace Application.Queries.User.Notifications.GetNotificationSettings;

public class GetNotificationSettingsQueryHandler(INotificationRepository notifications)
    : IRequestHandler<GetNotificationSettingsQuery, Either<Error, NotificationSettingsView>>
{
    public async Task<Either<Error, NotificationSettingsView>> Handle(GetNotificationSettingsQuery request, CancellationToken cancellationToken)
        => NotificationSettingsView.Of(await notifications.GetSettingsAsync(request.AuthorizeData.UserId, cancellationToken));
}
