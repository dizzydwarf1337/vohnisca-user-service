using Domain.Models.Users.Enums;

namespace Domain.Models.Users;

// What one person who has played with another thinks of them as a GM or as a player: one vote for each. A vote taken back
// is no row.
public class UserVote
{
    public Guid VoterId { get; init; }
    public Guid TargetId { get; init; }
    public PlayRole Role { get; init; }
    // 1 or -1.
    public int Value { get; init; }
}
