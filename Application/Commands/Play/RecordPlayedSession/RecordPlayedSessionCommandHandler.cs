using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Play.RecordPlayedSession;

public class RecordPlayedSessionCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<RecordPlayedSessionCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(RecordPlayedSessionCommand command, CancellationToken cancellationToken)
    {
        // Told of again (a redelivery, the history asked for): the first word stands.
        var known = await data.PlayedSessions.Where(p => p.SessionId == command.SessionId).Select(p => p.UserId).ToListAsync(cancellationToken);
        data.PlayedSessions.AddRange(command.Seats.Where(s => !known.Contains(s.UserId)));
        data.TableSeats.RemoveRange(await data.TableSeats.Where(s => s.SessionId == command.SessionId).ToListAsync(cancellationToken));

        // The planned session this table played (LinkGameSession); its reminders go with it.
        var planned = await data.PlannedSessions.Include(s => s.Party.Members)
            .Where(s => s.GameSessionId == command.SessionId && s.State == SessionState.Planned).ToListAsync(cancellationToken);
        foreach (var session in planned)
            session.MarkPlayed();
        await data.Plan(planned, time.GetUtcNow().UtcDateTime, cancellationToken);
        herald.Touch(planned.SelectMany(s => s.Party.Members).Select(m => m.UserId));
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
