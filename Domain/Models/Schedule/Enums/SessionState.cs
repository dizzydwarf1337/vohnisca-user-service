namespace Domain.Models.Schedule.Enums;

public enum SessionState
{
    Planned,
    Cancelled,
    // Its table was played (session-played); stored as int, so the value stays last.
    Played
}
