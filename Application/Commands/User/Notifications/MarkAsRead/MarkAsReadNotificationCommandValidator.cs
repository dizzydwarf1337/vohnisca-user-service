using FluentValidation;

namespace Application.Commands.User.Notifications.MarkAsRead;

public class MarkAsReadNotificationCommandValidator : AbstractValidator<MarkAsReadNotificationCommand>
{
    public MarkAsReadNotificationCommandValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().When(x => !x.All);
        RuleFor(x => x.Ids).Empty().When(x => x.All);
        RuleFor(x => x.Ids).Must(ids => ids is null || ids.Count <= 100).WithMessage("At most 100 notifications at once.");
    }
}
