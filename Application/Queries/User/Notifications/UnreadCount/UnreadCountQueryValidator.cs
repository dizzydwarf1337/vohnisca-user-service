using FluentValidation;

namespace Application.Queries.User.Notifications.UnreadCount;

public class UnreadCountQueryValidator : AbstractValidator<UnreadCountQuery>
{
    public UnreadCountQueryValidator()
    {
        RuleFor(x => x.Locale).MaximumLength(10);
    }
}
