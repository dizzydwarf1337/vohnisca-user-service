using Application.Core.Mediatr.Requests;
using FluentValidation;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.SetSessionPlan;

// Quiet: nobody is told, the plan is the game master's.
public class SetSessionPlanCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
    // Null takes the plan off.
    public Guid? PlanId { get; set; }
}

public class SetSessionPlanCommandValidator : AbstractValidator<SetSessionPlanCommand>
{
    public SetSessionPlanCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        // An empty id is no plan of the campaign service: the master would keep a plan nobody finds.
        RuleFor(x => x.PlanId).NotEqual(Guid.Empty);
    }
}
