using Application.Core.Notifications;
using Application.Interfaces.Notifications;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;

namespace Application.Commands.User.Notifications.SetNotificationSettings;

public class SetNotificationSettingsCommandHandler(INotificationInbox inbox)
    : IRequestHandler<SetNotificationSettingsCommand, Either<Error, NotificationSettingsView>>
{
    public async Task<Either<Error, NotificationSettingsView>> Handle(SetNotificationSettingsCommand request, CancellationToken cancellationToken)
    {
        var changed = await inbox.ChangeSettingsAsync(request.AuthorizeData.UserId, settings =>
        {
            if (request.MailEnabled is { } enabled) settings.MailEnabled = enabled;
            foreach (var kind in request.Kinds ?? []) settings.Switch(kind.Code, kind.Site, kind.Mail);
        }, cancellationToken);
        if (changed is null) return Refusal.UserNotFound;
        return NotificationSettingsView.Of(changed);
    }
}
