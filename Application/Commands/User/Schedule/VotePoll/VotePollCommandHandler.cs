using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.VotePoll;

public class VotePollCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<VotePollCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(VotePollCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        if (await data.PollOf(command.Id, userId, cancellationToken) is not { } poll)
            return Refusal.PollNotFound;
        if (!poll.TakesVotes(time.GetUtcNow().UtcDateTime))
            return Refusal.PollClosed;

        var votes = command.Votes.DistinctBy(v => v.OptionId).ToDictionary(v => v.OptionId, v => v.Kind);
        foreach (var option in poll.Options)
        {
            var mine = option.Votes.FirstOrDefault(v => v.UserId == userId);
            if (!votes.TryGetValue(option.Id, out var kind))
            {
                if (mine is not null) option.Votes.Remove(mine);
            }
            else if (mine is null) option.Votes.Add(new PollVote { OptionId = option.Id, UserId = userId, Kind = kind });
            else mine.Kind = kind;
        }
        // It asked for a vote, and has it.
        foreach (var asked in await data.Notifications.Where(n => n.SubjectId == poll.Id && n.UserId == userId && !n.IsRead && n.Kind == NotificationKind.PollStarted).ToListAsync(cancellationToken))
            asked.MarkAsRead();
        herald.Touch(poll.Party.Members.Select(m => m.UserId));
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
