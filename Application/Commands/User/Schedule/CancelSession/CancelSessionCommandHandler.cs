using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.CancelSession;

public class CancelSessionCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<CancelSessionCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(CancelSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await data.SessionOf(command.Id, userId, cancellationToken) is not { } session)
            return Refusal.SessionNotFound;
        if (!session.Party.May(userId, ScheduleRights.Cancel))
            return Refusal.Denied(ScheduleRights.Cancel);
        if (session.StartsAt <= now)
            return Refusal.SessionOver;

        var sessions = (await data.AndFollowing(session, command.Following, cancellationToken)).Where(s => s.State == SessionState.Planned).ToList();
        foreach (var each in sessions)
            each.Cancel(command.Reason);
        if (command.Following && session.Series is { } series)
        {
            series.Stopped = true;
            await data.Plan(series, now, cancellationToken);
        }
        await data.Plan(sessions, now, cancellationToken);

        var members = session.Party.Members.Select(m => m.UserId).ToList();
        if (sessions.Count > 0)
        {
            foreach (var each in sessions)
                await herald.Forget(each.Id, cancellationToken, NotificationKind.SessionPlanned, NotificationKind.SessionMoved, NotificationKind.SessionChanged,
                    NotificationKind.SessionRestored, NotificationKind.SessionUnanswered, NotificationKind.SessionReminder);
            await herald.Say(members, sessions[0], session.Party, new Herald.Word(NotificationKind.SessionCancelled)
            {
                By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken), Reason = sessions[0].CancelReason, Dates = sessions,
            }, cancellationToken);
        }
        herald.Touch(members);
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
