namespace Domain.Models.Schedule;

// The user can't play then. The others see that they are busy, never why.
public class BusyTime
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public string? Note { get; init; }
}
