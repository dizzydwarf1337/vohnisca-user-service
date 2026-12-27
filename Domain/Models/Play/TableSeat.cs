namespace Domain.Models.Play;

// The user sits at a live table. The session service repeats it while the session lasts; a seat not repeated is empty.
public class TableSeat
{
    public static readonly TimeSpan Stale = TimeSpan.FromMinutes(12);

    public Guid UserId { get; init; }
    public Guid SessionId { get; init; }
    public string CampaignTitle { get; set; } = string.Empty;
    public DateTime SeenAt { get; set; }
}
