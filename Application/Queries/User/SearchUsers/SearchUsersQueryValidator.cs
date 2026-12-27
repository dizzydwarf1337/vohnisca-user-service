using FluentValidation;

namespace Application.Queries.User.SearchUsers;

public class SearchUsersQueryValidator : AbstractValidator<SearchUsersQuery>
{
    public SearchUsersQueryValidator() => RuleFor(x => x.Search).NotEmpty().MaximumLength(50);
}
