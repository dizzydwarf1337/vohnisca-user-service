using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.DeleteBusyTime;

public class DeleteBusyTimeCommandHandler(IUserData data, Herald herald) : IRequestHandler<DeleteBusyTimeCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(DeleteBusyTimeCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        if (await data.BusyTimes.FirstOrDefaultAsync(b => b.Id == command.Id && b.UserId == userId, cancellationToken) is not { } busy)
            return Refusal.BusyTimeNotFound;
        data.BusyTimes.Remove(busy);
        herald.Touch([userId]);
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
