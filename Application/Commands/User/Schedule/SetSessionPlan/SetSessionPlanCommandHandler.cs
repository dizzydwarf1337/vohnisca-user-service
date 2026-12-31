using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.SetSessionPlan;

public class SetSessionPlanCommandHandler(IUserData data, Herald herald) : IRequestHandler<SetSessionPlanCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(SetSessionPlanCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        if (await data.SessionOf(command.Id, userId, cancellationToken) is not { } session)
            return Refusal.SessionNotFound;
        // Players never have it: this is the game master and the co-masters who plan.
        if (!session.Party.May(userId, ScheduleRights.Plan))
            return Refusal.Denied(ScheduleRights.Plan);
        if (session.State == SessionState.Cancelled)
            return Refusal.SessionCancelled;
        // No check of the start: the plan may be chosen at the table already.
        if (session.State == SessionState.Played)
            return Refusal.SessionOver;

        session.SetPlan(command.PlanId);
        // Only those who see the plan read the schedule again.
        herald.Touch(session.Party.Members.Where(m => m.Role != MemberRole.Player).Select(m => m.UserId));
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
