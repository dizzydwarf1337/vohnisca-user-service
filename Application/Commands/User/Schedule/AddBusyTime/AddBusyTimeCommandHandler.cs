using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Schedule;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Commands.User.Schedule.AddBusyTime;

public class AddBusyTimeCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<AddBusyTimeCommand, Either<Error, Guid>>
{
    public const int AtMost = 200;

    public async Task<Either<Error, Guid>> Handle(AddBusyTimeCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await data.BusyTimes.CountAsync(b => b.UserId == userId && b.To > now, cancellationToken) >= AtMost)
            return Refusal.TooMuchBusyTime;
        var busy = new BusyTime
        {
            UserId = userId, From = command.From.UtcDateTime, To = command.To.UtcDateTime, Note = string.IsNullOrWhiteSpace(command.Note) ? null : command.Note.Trim(),
        };
        data.BusyTimes.Add(busy);
        herald.Touch([userId]);
        await herald.Save(cancellationToken);
        return busy.Id;
    }
}
