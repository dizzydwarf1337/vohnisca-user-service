using Domain.Models.Schedule.Enums;

namespace Domain.Models.Schedule;

// When shall we play: anyone in the campaign offers the times, everyone votes, whoever may plan settles it.
public class SessionPoll
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CampaignId { get; init; }
    public Party Party { get; init; } = null!;
    public Guid StartedBy { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public int Minutes { get; init; }
    public string TimeZone { get; init; } = "UTC";
    public DateTime CreatedAt { get; init; }
    public DateTime? ClosesAt { get; init; }
    public PollState State { get; set; }
    public Guid? SessionId { get; set; }
    public List<PollOption> Options { get; init; } = [];

    // The last of its times has come, and nobody chose.
    public bool TakesVotes(DateTime now) => State == PollState.Open && (ClosesAt is null || now < ClosesAt) && Options.Any(o => o.StartsAt > now);
}

public class PollOption
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid PollId { get; init; }
    public DateTime StartsAt { get; init; }
    public List<PollVote> Votes { get; init; } = [];
}

public class PollVote
{
    public Guid OptionId { get; init; }
    public Guid UserId { get; init; }
    public VoteKind Kind { get; set; }
}
