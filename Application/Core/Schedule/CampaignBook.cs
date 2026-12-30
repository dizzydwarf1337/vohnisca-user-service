using System.Collections.Concurrent;
using Application.Commands.Schedule.ApplyMembership;
using Application.Interfaces.Campaigns;
using Application.Interfaces.Data;
using Application.Core.Mediatr.Requests;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Core.Schedule;

// When each user's campaigns were last compared with the campaign service. An instance's own: a second one asks once more.
public sealed class CampaignChecks
{
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<Guid, DateTime> _checked = new();

    public bool Due(Guid userId, DateTime now)
    {
        if (_checked.TryGetValue(userId, out var at) && now - at < Every) return false;
        _checked[userId] = now;
        return true;
    }

    public void Again(Guid userId) => _checked.TryRemove(userId, out _);
}

// The campaigns this service knows are kept by campaign-member-changed. What the event doesn't tell (the title, a campaign
// deleted, those older than this service) is read from the campaign service now and then, when their member looks.
public sealed class CampaignBook(IUserData data, ICampaigns campaigns, IServiceScopeFactory scopes, CampaignChecks checks, TimeProvider time)
{
    // The campaign for its member; one not known yet, or by its members alone, is asked for at once.
    public async Task<Party?> PartyFor(AuthorizeData user, Guid campaignId, CancellationToken ct)
    {
        var theirs = data.Parties.Include(p => p.Members)
            .Where(p => p.CampaignId == campaignId && p.Members.Any(m => m.UserId == user.UserId));
        if (!await theirs.AnyAsync(p => p.Title != string.Empty, ct)) await Refresh(user, ct, now: true);
        return await theirs.FirstOrDefaultAsync(ct);
    }

    public async Task Refresh(AuthorizeData user, CancellationToken ct, bool now = false)
    {
        // The event of a campaign just created comes without its title.
        if (now || await data.Parties.AnyAsync(p => p.Title == string.Empty && p.Members.Any(m => m.UserId == user.UserId), ct))
            checks.Again(user.UserId);
        if (!checks.Due(user.UserId, time.GetUtcNow().UtcDateTime)) return;

        // Read before the campaign service is asked: one joined in between is not taken for one left.
        var known = await data.Parties.AsNoTracking().Include(p => p.Members)
            .Where(p => p.Members.Any(m => m.UserId == user.UserId)).ToDictionaryAsync(p => p.CampaignId, ct);
        if (await campaigns.Mine(user.Token, ct) is not { } mine)
        {
            checks.Again(user.UserId);
            return;
        }

        foreach (var campaign in mine)
        {
            var party = known.GetValueOrDefault(campaign.Id);
            var same = party is not null && party.Title == campaign.Title && campaign.Members is { } members
                && members.Select(m => (m.UserId, ApplyMembershipCommandHandler.RoleOf(m.Role), m.IsPlayer)).ToHashSet()
                    .SetEquals(party.Members.Select(m => (m.UserId, m.Role, m.IsPlayer)));
            if (!same && await campaigns.MembershipOf(campaign.Id, user.Token, ct) is { } membership)
            {
                // On its own: the event may bring the same at the same time, and the one that loses leaves nothing behind.
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new ApplyMembershipCommand { Membership = membership, Title = campaign.Title }, ct);
            }
        }

        foreach (var party in known.Values.Where(p => mine.All(c => c.Id != p.CampaignId)))
            // A game master doesn't leave a campaign, so it is deleted; its sessions go with it.
            if (party.Member(user.UserId)!.Role == MemberRole.Master)
                await Drop(party.CampaignId, ct);
            else
                await data.PartyMembers.Where(m => m.CampaignId == party.CampaignId && m.UserId == user.UserId).ExecuteDeleteAsync(ct);
    }

    // On its own: the schedule is read several times at once, and whoever comes second finds it dropped already.
    private async Task Drop(Guid campaignId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var own = scope.ServiceProvider.GetRequiredService<IUserData>();
        await own.DropParty(campaignId, ct);
        try
        {
            await own.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
        }
    }
}
