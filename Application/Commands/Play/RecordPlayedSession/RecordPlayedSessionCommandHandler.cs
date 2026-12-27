using Application.Interfaces.Data;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Play.RecordPlayedSession;

public class RecordPlayedSessionCommandHandler(IUserData data) : IRequestHandler<RecordPlayedSessionCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(RecordPlayedSessionCommand command, CancellationToken cancellationToken)
    {
        // Told of again (a redelivery, the history asked for): the first word stands.
        var known = await data.PlayedSessions.Where(p => p.SessionId == command.SessionId).Select(p => p.UserId).ToListAsync(cancellationToken);
        data.PlayedSessions.AddRange(command.Seats.Where(s => !known.Contains(s.UserId)));
        data.TableSeats.RemoveRange(await data.TableSeats.Where(s => s.SessionId == command.SessionId).ToListAsync(cancellationToken));
        await data.SaveChangesAsync(cancellationToken);
        return Unit.Default;
    }
}
