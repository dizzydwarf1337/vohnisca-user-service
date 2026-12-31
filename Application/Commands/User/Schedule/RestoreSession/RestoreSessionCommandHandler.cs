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

namespace Application.Commands.User.Schedule.RestoreSession;

public class RestoreSessionCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<RestoreSessionCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(RestoreSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await data.SessionOf(command.Id, userId, cancellationToken) is not { } session)
            return Refusal.SessionNotFound;
        if (!session.Party.May(userId, ScheduleRights.Cancel))
            return Refusal.Denied(ScheduleRights.Cancel);
        if (session.State == SessionState.Planned)
            return Unit.Default;
        // Restore brings back a cancelled one only: played is not taken back, and it may be earlier than its date.
        if (session.State == SessionState.Played || session.StartsAt <= now)
            return Refusal.SessionOver;

        session.Restore();
        await data.Plan(session, now, cancellationToken);
        await herald.Forget(session.Id, cancellationToken, NotificationKind.SessionCancelled);
        var members = session.Party.Members.Select(m => m.UserId).ToList();
        await herald.Say(members, session, session.Party, new Herald.Word(NotificationKind.SessionRestored)
        {
            By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken),
        }, cancellationToken);
        herald.Touch(members);
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
