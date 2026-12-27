using Application.Core.Requests;
using FluentValidation;

namespace Application.Queries.User.FriendRequests.GetFriends;

public class GetFriendsQueryValidator : AbstractValidator<GetFriendsQuery>
{
    public GetFriendsQueryValidator() => RuleFor(x => x.Pagination).NotNull().SetValidator(new PaginationValidator());
}
