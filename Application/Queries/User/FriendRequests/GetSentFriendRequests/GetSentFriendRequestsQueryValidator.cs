using Application.Core.Requests;
using FluentValidation;

namespace Application.Queries.User.FriendRequests.GetSentFriendRequests;

public class GetSentFriendRequestsQueryValidator : AbstractValidator<GetSentFriendRequestsQuery>
{
    public GetSentFriendRequestsQueryValidator() => RuleFor(x => x.Pagination).NotNull().SetValidator(new PaginationValidator());
}
