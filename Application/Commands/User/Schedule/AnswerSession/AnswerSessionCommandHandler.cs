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

namespace Application.Commands.User.Schedule.AnswerSession;

public class AnswerSessionCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<AnswerSessionCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(AnswerSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await data.SessionOf(command.Id, userId, cancellationToken) is not { } session)
            return Refusal.SessionNotFound;
        if (session.State == SessionState.Cancelled)
            return Refusal.SessionCancelled;
        // One may still be late until the end, unless it was played before its date.
        if (session.State == SessionState.Played || session.EndsAt <= now)
            return Refusal.SessionOver;

        var changed = false;
        foreach (var each in await data.AndFollowing(session, command.Following, cancellationToken))
            changed |= each.Answer(userId, command.Answer, command.Comment, now);

        if (changed)
        {
            // The one who planned it hears the last word only.
            data.Notifications.RemoveRange(await data.Notifications
                .Where(n => n.SubjectId == session.Id && n.ActorId == userId && !n.IsRead && n.Kind == NotificationKind.SessionAnswered).ToListAsync(cancellationToken));
            data.Notifications.RemoveRange(await data.Notifications
                .Where(n => n.SubjectId == session.Id && n.UserId == userId && !n.IsRead && n.Kind == NotificationKind.SessionUnanswered).ToListAsync(cancellationToken));
            if (command.Answer is { } answer && session.Party.Schedules(session.PlannedBy))
                await herald.Say([session.PlannedBy], session, session.Party, new Herald.Word(NotificationKind.SessionAnswered)
                {
                    By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken), Answer = answer, Reason = command.Comment?.Trim() is { Length: > 0 } said ? said : null,
                }, cancellationToken);
        }
        herald.Touch(session.Party.Members.Select(m => m.UserId));
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
