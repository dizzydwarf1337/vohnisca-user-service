using Domain.Models.Schedule.Enums;

namespace Domain.Models.Schedule;

public class PlannedSession
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CampaignId { get; init; }
    public Party Party { get; init; } = null!;
    public Guid? SeriesId { get; init; }
    public SessionSeries? Series { get; init; }

    public SessionTerms Terms { get; private set; } = new();
    public DateTime StartsAt { get; private set; }
    // The planner's: what "every Friday at seven" and a letter to one who set no zone go by.
    public string TimeZone { get; private set; } = "UTC";

    public SessionState State { get; private set; }
    public string? CancelReason { get; private set; }
    public Guid PlannedBy { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? NudgedAt { get; set; }
    // Goes up with every change: a calendar takes the newer one.
    public int Revision { get; private set; }

    // Of the campaign service (a plan) and the session service (a table), so no foreign keys. Not in Terms: a series would copy them.
    public Guid? PlanId { get; private set; }
    // The table that plays it: its session-played marks this one played.
    public Guid? GameSessionId { get; private set; }

    public List<SessionAnswer> Answers { get; init; } = [];

    public DateTime EndsAt => StartsAt.AddMinutes(Terms.Minutes);
    public DateTime? AnswerBy => Terms.AnswerHours is { } hours ? StartsAt.AddHours(-hours) : null;

    public static PlannedSession Of(Guid campaignId, Guid plannedBy, SessionTerms terms, DateTime startsAt, string timeZone, DateTime now, Guid? seriesId = null)
        => new() { CampaignId = campaignId, PlannedBy = plannedBy, Terms = terms, StartsAt = startsAt, TimeZone = timeZone, CreatedAt = now, SeriesId = seriesId };

    // True when it moved: the answers were given for another time, and all but the mover's go.
    public bool Change(SessionTerms terms, DateTime startsAt, string timeZone, Guid by)
    {
        var moved = StartsAt != startsAt;
        (Terms, StartsAt, TimeZone) = (terms, startsAt, timeZone);
        Revision++;
        if (!moved) return false;
        Answers.RemoveAll(a => a.UserId != by);
        NudgedAt = null;
        return true;
    }

    public void Cancel(string? reason)
    {
        (State, CancelReason) = (SessionState.Cancelled, string.IsNullOrWhiteSpace(reason) ? null : reason.Trim());
        Revision++;
    }

    public void Restore()
    {
        (State, CancelReason) = (SessionState.Planned, null);
        Revision++;
    }

    // The Revision stays in these: the calendar shows neither the plan nor the table.
    // A table linked for another plan doesn't play this one.
    public void SetPlan(Guid? planId)
    {
        if (PlanId == planId) return;
        (PlanId, GameSessionId) = (planId, null);
    }

    public void Link(Guid? gameSessionId) => GameSessionId = gameSessionId;

    // Goes up: a calendar that has the evening takes the played one as a change of it.
    public void MarkPlayed()
    {
        State = SessionState.Played;
        Revision++;
    }

    // Null takes the answer back. True when the answer itself is another one, not only its comment.
    public bool Answer(Guid userId, AnswerKind? kind, string? comment, DateTime now)
    {
        var said = Answers.FirstOrDefault(a => a.UserId == userId);
        if (kind is not { } answer)
        {
            if (said is not null) Answers.Remove(said);
            return said is not null;
        }
        var changed = said?.Kind != answer;
        if (said is null) Answers.Add(said = new SessionAnswer { SessionId = Id, UserId = userId });
        (said.Kind, said.Comment, said.AnsweredAt) = (answer, string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(), now);
        return changed;
    }
}

public class SessionAnswer
{
    public Guid SessionId { get; init; }
    public Guid UserId { get; init; }
    public AnswerKind Kind { get; set; }
    public string? Comment { get; set; }
    public DateTime AnsweredAt { get; set; }
}
