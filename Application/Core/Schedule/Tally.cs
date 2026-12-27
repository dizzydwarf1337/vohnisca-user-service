using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;

namespace Application.Core.Schedule;

// Of those who play; whoever only runs the game isn't counted.
public sealed record Tally(int Going, int Maybe, int NotGoing, int Silent)
{
    public static Tally Of(PlannedSession session, Party party)
    {
        var players = party.Members.Where(m => m.Plays).Select(m => m.UserId).ToHashSet();
        int Said(AnswerKind kind) => session.Answers.Count(a => a.Kind == kind && players.Contains(a.UserId));
        var (going, maybe, no) = (Said(AnswerKind.Going), Said(AnswerKind.Maybe), Said(AnswerKind.NotGoing));
        return new Tally(going, maybe, no, players.Count - going - maybe - no);
    }

    public static IEnumerable<Guid> Unanswered(PlannedSession session, Party party)
        => party.Members.Select(m => m.UserId).Where(id => session.Answers.All(a => a.UserId != id));
}
