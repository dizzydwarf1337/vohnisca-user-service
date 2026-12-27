using Application.Interfaces.Campaigns;
using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Schedule.ApplyMembership;

public class ApplyMembershipCommandHandler(IUserData data, IUserNotifier notifier, TimeProvider time) : IRequestHandler<ApplyMembershipCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(ApplyMembershipCommand command, CancellationToken cancellationToken)
    {
        var (campaignId, version, members) = command.Membership;
        var party = await data.Parties.Include(p => p.Members).FirstOrDefaultAsync(p => p.CampaignId == campaignId, cancellationToken);
        if (party is null)
            data.Parties.Add(party = new Party { CampaignId = campaignId, Version = -1 });
        if (command.Title is { } title)
            party.Title = title.Length > 255 ? title[..255] : title;

        List<Guid> touched = [];
        if (version > party.Version)
        {
            touched = party.Members.Select(m => m.UserId).Union(members.Select(m => m.UserId)).ToList();
            await Replace(party, members, cancellationToken);
            party.Version = version;
        }
        await data.SaveChangesAsync(cancellationToken);
        if (touched.Count > 0)
            await notifier.ScheduleChanged(touched);
        return Unit.Default;
    }

    private async Task Replace(Party party, List<ICampaigns.Member> members, CancellationToken ct)
    {
        var gone = party.Members.Where(m => members.All(x => x.UserId != m.UserId)).ToList();
        foreach (var member in gone)
            party.Members.Remove(member);
        foreach (var member in members)
        {
            var known = party.Member(member.UserId);
            if (known is null)
                party.Members.Add(known = new PartyMember { CampaignId = party.CampaignId, UserId = member.UserId });
            known.Role = RoleOf(member.Role);
            known.IsPlayer = member.IsPlayer;
            known.Rights = known.Role switch
            {
                MemberRole.Master => ScheduleRights.All,
                MemberRole.CoMaster => ScheduleRightsExtensions.Of(member.Permissions ?? []),
                _ => ScheduleRights.None,
            };
        }
        if (gone.Count == 0) return;

        // What they said of the sessions to come is no longer about them.
        var ids = gone.Select(m => m.UserId).ToList();
        var now = time.GetUtcNow().UtcDateTime;
        data.SessionAnswers.RemoveRange(await data.PlannedSessions.Where(s => s.CampaignId == party.CampaignId && s.StartsAt > now)
            .SelectMany(s => s.Answers).Where(a => ids.Contains(a.UserId)).ToListAsync(ct));
        data.PollVotes.RemoveRange(await data.SessionPolls.Where(p => p.CampaignId == party.CampaignId && p.State == PollState.Open)
            .SelectMany(p => p.Options).SelectMany(o => o.Votes).Where(v => ids.Contains(v.UserId)).ToListAsync(ct));
    }

    public static MemberRole RoleOf(string role) => role switch
    {
        "master" => MemberRole.Master,
        "co_master" => MemberRole.CoMaster,
        _ => MemberRole.Player,
    };
}
