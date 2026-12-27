using MassTransit;

namespace Application.Events;

// For the mail service: a letter to one person about a session or a poll, with all it says. Kind is a NotificationKind;
// Locale and TimeZone are the reader's. Calendar is an .ics to attach.
[EntityName("schedule-letter")]
[MessageUrn("vohnisca:schedule-letter")]
public record ScheduleLetterEvent
{
    public string Kind { get; init; } = "";
    public string UserMail { get; init; } = "";
    public string UserName { get; init; } = "";
    public string Locale { get; init; } = "en";
    public string TimeZone { get; init; } = "UTC";
    public Guid? SessionId { get; init; }
    public Guid? PollId { get; init; }
    public string Campaign { get; init; } = "";
    public string Title { get; init; } = "";
    public string Notes { get; init; } = "";
    public string Place { get; init; } = "";
    public DateTime? StartsAt { get; init; }
    public DateTime? WasAt { get; init; }
    public int Minutes { get; init; }
    public string? By { get; init; }
    public string? Reason { get; init; }
    public DateTime? AnswerBy { get; init; }
    // The reader's own answer: going, maybe; null — not given.
    public string? Answer { get; init; }
    // Of a series the first dates, of a poll the times to choose from.
    public IReadOnlyList<DateTime> Dates { get; init; } = [];
    public bool Repeats { get; init; }
    public int Going { get; init; }
    public int Maybe { get; init; }
    public int NotGoing { get; init; }
    public int Silent { get; init; }
    public int? MinPlayers { get; init; }
    public string? Calendar { get; init; }
}
