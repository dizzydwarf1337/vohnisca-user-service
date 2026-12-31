using Application.Core.Mediatr.Requests;
using FluentValidation;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.LinkGameSession;

// The gateway's, when a plan is opened at a table: the session planned with that plan is the one the table plays.
// None planned with it is no refusal: most tables have none.
public class LinkGameSessionCommand : UserRequest<Unit>
{
    public Guid CampaignId { get; set; }
    // Null: the plan is taken off the table, which then plays no session of the schedule.
    public Guid? PlanId { get; set; }
    public Guid GameSessionId { get; set; }
}

public class LinkGameSessionCommandValidator : AbstractValidator<LinkGameSessionCommand>
{
    public LinkGameSessionCommandValidator()
    {
        RuleFor(x => x.CampaignId).NotEmpty();
        RuleFor(x => x.PlanId).NotEqual(Guid.Empty);
        RuleFor(x => x.GameSessionId).NotEmpty();
    }
}
