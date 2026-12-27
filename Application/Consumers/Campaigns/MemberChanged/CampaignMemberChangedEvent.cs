using Application.Interfaces.Campaigns;
using MassTransit;

namespace Application.Consumers.Campaigns.MemberChanged;

// The campaign service's contract: the whole membership after a change.
[EntityName("campaign-member-changed")]
[MessageUrn("vohnisca:campaign-member-changed")]
public record CampaignMemberChangedEvent(Guid CampaignId, long MembershipVersion, List<ICampaigns.Member> Members);
