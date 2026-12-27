using Application.Core.Requests;
using FluentValidation;

namespace Application.Queries.User.FriendRequests.GetFriendRequests;

public class GetFriendRequestsQueryValidator : AbstractValidator<GetFriendRequestsQuery>
{
    public GetFriendRequestsQueryValidator() => RuleFor(x => x.Pagination).NotNull().SetValidator(new PaginationValidator());
}
