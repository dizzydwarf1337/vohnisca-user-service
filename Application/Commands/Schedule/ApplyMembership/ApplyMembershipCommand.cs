using Application.Core.Mediatr.Requests;
using Application.Interfaces.Campaigns;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Schedule.ApplyMembership;

public class ApplyMembershipCommand : PublicRequest<Unit>
{
    public ICampaigns.Membership Membership { get; set; }
    // The event doesn't say it.
    public string? Title { get; set; }
}
