using Domain.Models.Schedule.Enums;

namespace Domain.Models.Schedule;

// Something to be done at a time. It is in the same database as what it is about, so it is written and dropped together
// with it, and a restart forgets nothing.
public class Job
{
    public const int MaxAttempts = 8;

    public Guid Id { get; init; } = Guid.NewGuid();
    public JobKind Kind { get; init; }
    public Guid SubjectId { get; init; }
    public int Arg { get; init; }
    public DateTime DueAt { get; private set; }
    public DateTime? DoneAt { get; set; }
    public int Attempts { get; private set; }
    public string? Error { get; private set; }

    public static Job Of(JobKind kind, Guid subject, DateTime dueAt, int arg = 0) => new() { Kind = kind, SubjectId = subject, Arg = arg, DueAt = dueAt };

    public void Again(DateTime dueAt) => (DueAt, DoneAt, Attempts, Error) = (dueAt, null, 0, null);

    // Tried again after 1, 2, 4… minutes; after MaxAttempts it stays as it is, with its error.
    public void Failed(string error, DateTime now)
    {
        DueAt = now.AddMinutes(1 << Attempts);
        Attempts++;
        Error = error.Length > 500 ? error[..500] : error;
    }
}
