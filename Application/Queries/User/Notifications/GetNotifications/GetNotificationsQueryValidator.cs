using Application.Core.Requests;
using FluentValidation;

namespace Application.Queries.User.Notifications.GetNotifications;

public class GetNotificationsQueryValidator : AbstractValidator<GetNotificationsQuery>
{
    public GetNotificationsQueryValidator() => RuleFor(x => x.Pagination).NotNull().SetValidator(new PaginationValidator());
}
