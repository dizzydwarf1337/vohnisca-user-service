using FluentValidation;

namespace Application.Core.Requests;

public class PaginationValidator : AbstractValidator<PaginationSpecification>
{
    public const int Most = 100;

    public PaginationValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Most);
    }
}
