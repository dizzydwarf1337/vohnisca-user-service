namespace Domain.Models.Play;

// What one session was to one user: written once when the session is over, whatever number of times it is told of.
// The profile's numbers are sums of these.
public class PlayedSession
{
    public Guid SessionId { get; init; }
    public Guid UserId { get; init; }
    public Guid CampaignId { get; init; }
    public string CampaignTitle { get; init; } = string.Empty;
    public bool AsGm { get; init; }
    public Guid? CharacterId { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime EndedAt { get; init; }
    public int Minutes { get; init; }
    public int DiceRolled { get; init; }
    // Natural twenties and ones of the d20s that counted.
    public int Twenties { get; init; }
    public int Ones { get; init; }
    public int Fights { get; init; }
}
