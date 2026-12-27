using Domain.Models.Schedule.Enums;

namespace Domain.Models.Schedule;

// A campaign as this service knows it: whom its sessions are planned for and who may plan them. The campaign service has
// the truth; a newer version of the membership replaces this one whole.
public class Party
{
    public Guid CampaignId { get; init; }
    public string Title { get; set; } = string.Empty;
    public long Version { get; set; }
    public List<PartyMember> Members { get; init; } = [];

    public PartyMember? Member(Guid userId) => Members.FirstOrDefault(m => m.UserId == userId);
    public bool CanPlan(Guid userId) => Member(userId)?.CanPlan == true;
}

public class PartyMember
{
    public Guid CampaignId { get; init; }
    public Guid UserId { get; init; }
    public MemberRole Role { get; set; }
    // A game master may have a character of their own at the table.
    public bool IsPlayer { get; set; }
    // The game master, or a co-master who may lead sessions.
    public bool CanPlan { get; set; }

    public bool Plays => Role == MemberRole.Player || IsPlayer;
}
