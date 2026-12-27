using FluentValidation;

namespace Application.Queries.User.Notifications.ListMyNotifications;

public class ListMyNotificationsQueryValidator : AbstractValidator<ListMyNotificationsQuery>
{
    public ListMyNotificationsQueryValidator()
    {
        // 90 days of one person's news are far fewer pages; without a bound the offset overflows.
        RuleFor(x => x.Page).InclusiveBetween(1, 100000);
    }
}
