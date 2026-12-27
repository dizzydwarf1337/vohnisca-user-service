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

namespace Application.Commands.User.Schedule.DropPoll;

public class DropPollCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<DropPollCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(DropPollCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        if (await data.PollOf(command.Id, userId, cancellationToken) is not { } poll)
            return Refusal.PollNotFound;
        if (poll.StartedBy != userId && !poll.Party.May(userId, ScheduleRights.Polls))
            return Refusal.Denied(ScheduleRights.Polls);
        if (poll.State != PollState.Open)
            return Refusal.PollClosed;

        poll.State = PollState.Dropped;
        await data.Plan(poll, time.GetUtcNow().UtcDateTime, cancellationToken);
        await herald.Forget(poll.Id, cancellationToken, NotificationKind.PollStarted, NotificationKind.PollEnded);
        var members = poll.Party.Members.Select(m => m.UserId).ToList();
        await herald.Say(members, poll, poll.Party, new Herald.Word(NotificationKind.PollDropped)
        {
            By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken),
        }, cancellationToken);
        herald.Touch(members);
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
