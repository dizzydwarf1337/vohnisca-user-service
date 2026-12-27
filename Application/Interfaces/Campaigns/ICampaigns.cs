namespace Application.Interfaces.Campaigns;

// The campaign service, asked with the user's own token. Null: it didn't answer, which is no word about the campaigns.
public interface ICampaigns
{
    Task<IReadOnlyList<Campaign>?> Mine(string token, CancellationToken ct);
    // The whole membership with the co-masters' permissions, at its version.
    Task<Membership?> MembershipOf(Guid campaignId, string token, CancellationToken ct);

    public sealed record Campaign(Guid Id, string Title, List<Member>? Members);
    public sealed record Member(Guid UserId, string Role, bool IsPlayer = false, List<string>? Permissions = null);
    public sealed record Membership(Guid CampaignId, long MembershipVersion, List<Member> Members);
}
