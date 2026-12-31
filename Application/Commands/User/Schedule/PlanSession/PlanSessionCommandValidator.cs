using FluentValidation;

namespace Application.Commands.User.Schedule.PlanSession;

public class PlanSessionCommandValidator : TermsValidator<PlanSessionCommand, Guid>
{
    public PlanSessionCommandValidator()
    {
        RuleFor(x => x.CampaignId).NotEmpty();
        RuleFor(x => x.PlanId).NotEqual(Guid.Empty);
        When(x => x.Repeat is not null, () =>
        {
            RuleFor(x => x.Repeat!.Kind).IsInEnum();
            RuleFor(x => x.Repeat!.Every).InclusiveBetween(1, 12);
            RuleFor(x => x.Repeat!.Count).InclusiveBetween(2, 200);
            RuleForEach(x => x.Repeat!.Days).IsInEnum();
        });
    }
}
