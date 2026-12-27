using Domain.Models.Notifications;
using FluentValidation;

namespace Application.Commands.User.Notifications.SetNotificationSettings;

public class SetNotificationSettingsCommandValidator : AbstractValidator<SetNotificationSettingsCommand>
{
    public SetNotificationSettingsCommandValidator()
    {
        RuleForEach(x => x.Kinds).Must(k => NotificationKinds.All.Contains(k?.Code)).WithMessage("Unknown kind of notification.");
    }
}
