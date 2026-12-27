namespace Domain.Models.Schedule;

// What a session is told of by, apart from when it is. A series gives its own to every date it writes.
public record SessionTerms
{
    public string Title { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    // An address or a link to a call.
    public string Place { get; init; } = string.Empty;
    public int Minutes { get; init; }
    // Fewer players than that, and the game may not take place.
    public int? MinPlayers { get; init; }
    // The answers are due so many hours before the start.
    public int? AnswerHours { get; init; }
}
