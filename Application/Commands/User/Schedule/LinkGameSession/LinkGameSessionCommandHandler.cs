using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.LinkGameSession;

public class LinkGameSessionCommandHandler(IUserData data, CampaignBook book, TimeProvider time) : IRequestHandler<LinkGameSessionCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(LinkGameSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await book.PartyFor(command.AuthorizeData, command.CampaignId, cancellationToken) is not { } party)
            return Refusal.CampaignNotFound;
        // By the role, not schedule.plan: a co-master who leads the table may not plan the schedule.
        if (party.Member(userId)?.Role is not (MemberRole.Master or MemberRole.CoMaster))
            return Refusal.Denied(ScheduleRights.Plan);

        var (planId, table) = (command.PlanId, command.GameSessionId);
        // planId != null first: EF reads PlanId == null as IS NULL, every session without a plan.
        var sessions = await data.PlannedSessions
            .Where(s => s.CampaignId == command.CampaignId && (s.GameSessionId == table
                || (planId != null && s.PlanId == planId && s.State == SessionState.Planned && s.StartsAt.AddMinutes(s.Terms.Minutes) > now)))
            .OrderBy(s => s.StartsAt).ThenBy(s => s.Id).ToListAsync(cancellationToken);
        // Taken off: nothing is chosen, the table only stops playing what it was linked for.
        // Told again (the plan opened once more, the game ran over its time): the one linked stays.
        var chosen = planId is null ? null
            : sessions.FirstOrDefault(s => s.GameSessionId == table && s.PlanId == planId && s.State == SessionState.Planned)
              ?? sessions.FirstOrDefault(s => s.PlanId == planId && s.State == SessionState.Planned && s.EndsAt > now);
        // Another plan opened at the table, or none: what it was linked for is not played by it. A played one keeps its table.
        foreach (var other in sessions.Where(s => s.GameSessionId == table && s != chosen && s.State != SessionState.Played))
            other.Link(null);
        chosen?.Link(table);
        await data.SaveChangesAsync(cancellationToken);
        return Unit.Default;
    }
}
