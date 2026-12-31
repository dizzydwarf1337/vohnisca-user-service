using Domain.Models.Schedule.Enums;

namespace Application.Commands.User.Schedule.PlanSession;

// Answers with the id of the session, of a series with its first one's.
public class PlanSessionCommand : TermsRequest<Guid>
{
    public Guid CampaignId { get; set; }
    public RepeatRule? Repeat { get; set; }
    // Of a series, the first date's only.
    public Guid? PlanId { get; set; }

    // Until, Count or neither: then it goes on until it is stopped. Days are for Weekly; the first date's is always in.
    public record RepeatRule(RepeatKind Kind, int Every = 1, DayOfWeek[]? Days = null, DateOnly? Until = null, int? Count = null);
}
