namespace Domain.Models.Users;

// Blocker wants nothing of Blocked: no requests, no messages, and neither finds the other.
public class UserBlock
{
    public Guid BlockerId { get; init; }
    public Guid BlockedId { get; init; }
    public virtual User Blocked { get; init; } = null!;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
