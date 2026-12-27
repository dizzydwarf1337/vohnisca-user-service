using Domain.Models.Schedule.Enums;

namespace Domain.Models.Schedule;

// A campaign as this service knows it: whom its sessions are planned for and who may do what with them. The campaign service has
// the truth; a newer version of the membership replaces this one whole.
public class Party
{
    public Guid CampaignId { get; init; }
    public string Title { get; set; } = string.Empty;
    public long Version { get; set; }
    public List<PartyMember> Members { get; init; } = [];

    public PartyMember? Member(Guid userId) => Members.FirstOrDefault(m => m.UserId == userId);
    public bool May(Guid userId, ScheduleRights right) => Member(userId)?.Rights.HasFlag(right) == true;
    // Has a hand in the schedule at all.
    public bool Schedules(Guid userId) => Member(userId) is { Rights: not ScheduleRights.None };
}

public class PartyMember
{
    public Guid CampaignId { get; init; }
    public Guid UserId { get; init; }
    public MemberRole Role { get; set; }
    // A game master may have a character of their own at the table.
    public bool IsPlayer { get; set; }
    public ScheduleRights Rights { get; set; }

    public bool Plays => Role == MemberRole.Player || IsPlayer;
}
