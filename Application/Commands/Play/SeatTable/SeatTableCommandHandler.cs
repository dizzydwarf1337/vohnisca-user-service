using Application.Interfaces.Data;
using Domain.Models.Play;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Play.SeatTable;

public class SeatTableCommandHandler(IUserData data) : IRequestHandler<SeatTableCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(SeatTableCommand command, CancellationToken cancellationToken)
    {
        // Word that the table lives, come after word that it is over.
        if (await data.PlayedSessions.AnyAsync(p => p.SessionId == command.SessionId, cancellationToken))
            return Unit.Default;

        var seats = await data.TableSeats.Where(s => s.SessionId == command.SessionId).ToListAsync(cancellationToken);
        var users = command.UserIds.ToHashSet();
        foreach (var seat in seats)
            if (users.Remove(seat.UserId))
            {
                seat.CampaignTitle = command.CampaignTitle;
                seat.SeenAt = DateTime.UtcNow;
            }
            else data.TableSeats.Remove(seat);
        data.TableSeats.AddRange(users.Select(id => new TableSeat
        {
            UserId = id, SessionId = command.SessionId, CampaignTitle = command.CampaignTitle, SeenAt = DateTime.UtcNow,
        }));
        await data.SaveChangesAsync(cancellationToken);
        return Unit.Default;
    }
}
