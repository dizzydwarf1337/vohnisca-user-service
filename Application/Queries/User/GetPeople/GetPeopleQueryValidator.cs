using FluentValidation;

namespace Application.Queries.User.GetPeople;

public class GetPeopleQueryValidator : AbstractValidator<GetPeopleQuery>
{
    public GetPeopleQueryValidator() => RuleFor(x => x.Ids).Must(ids => ids is { Length: <= 200 });
}
