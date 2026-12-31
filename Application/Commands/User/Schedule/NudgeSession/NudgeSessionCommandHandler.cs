using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Commands.User.Schedule.NudgeSession;

public class NudgeSessionCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<NudgeSessionCommand, Either<Error, int>>
{
    public static readonly TimeSpan NotOftener = TimeSpan.FromHours(6);

    public async Task<Either<Error, int>> Handle(NudgeSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await data.SessionOf(command.Id, userId, cancellationToken) is not { } session)
            return Refusal.SessionNotFound;
        if (!session.Party.May(userId, ScheduleRights.Remind))
            return Refusal.Denied(ScheduleRights.Remind);
        if (session.State == SessionState.Cancelled)
            return Refusal.SessionCancelled;
        // Played may be earlier than its date.
        if (session.State == SessionState.Played || session.StartsAt <= now)
            return Refusal.SessionOver;
        if (now - session.NudgedAt < NotOftener)
            return Refusal.NudgedRecently;
        var silent = Tally.Unanswered(session, session.Party).Where(id => id != userId).ToList();
        if (silent.Count == 0)
            return Refusal.EveryoneAnswered;

        session.NudgedAt = now;
        await herald.Forget(session.Id, cancellationToken, NotificationKind.SessionUnanswered);
        await herald.Say(silent, session, session.Party, new Herald.Word(NotificationKind.SessionUnanswered)
        {
            By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken),
        }, cancellationToken);
        herald.Touch([userId]);
        await herald.Save(cancellationToken);
        return silent.Count;
    }
}
