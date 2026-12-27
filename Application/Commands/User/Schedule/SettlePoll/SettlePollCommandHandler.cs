using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Commands.User.Schedule.SettlePoll;

public class SettlePollCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<SettlePollCommand, Either<Error, Guid>>
{
    public async Task<Either<Error, Guid>> Handle(SettlePollCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await data.PollOf(command.Id, userId, cancellationToken) is not { } poll || poll.Options.FirstOrDefault(o => o.Id == command.OptionId) is not { } option)
            return Refusal.PollNotFound;
        if (!poll.Party.May(userId, ScheduleRights.Polls))
            return Refusal.Denied(ScheduleRights.Polls);
        // The votes may be over: that is when it is settled.
        if (poll.State != PollState.Open)
            return Refusal.PollClosed;
        if (option.StartsAt <= now)
            return Refusal.StartsInPast;

        var session = PlannedSession.Of(poll.CampaignId, userId,
            new SessionTerms { Title = poll.Title, Notes = poll.Notes, Place = command.Place?.Trim() ?? "", Minutes = poll.Minutes }, option.StartsAt, poll.TimeZone, now);
        foreach (var vote in option.Votes.Where(v => poll.Party.Member(v.UserId) is not null))
            session.Answer(vote.UserId, vote.Kind switch { VoteKind.Yes => AnswerKind.Going, VoteKind.IfNeeded => AnswerKind.Maybe, _ => AnswerKind.NotGoing }, null, now);
        session.Answer(userId, AnswerKind.Going, null, now);
        data.PlannedSessions.Add(session);
        (poll.State, poll.SessionId) = (PollState.Settled, session.Id);
        await data.Plan(session, now, cancellationToken);
        await data.Plan(poll, now, cancellationToken);

        var members = poll.Party.Members.Select(m => m.UserId).ToList();
        await herald.Forget(poll.Id, cancellationToken, NotificationKind.PollStarted, NotificationKind.PollEnded);
        await herald.Say(members, session, poll.Party, new Herald.Word(NotificationKind.PollSettled)
        {
            By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken),
        }, cancellationToken);
        herald.Touch(members);
        await herald.Save(cancellationToken);
        return session.Id;
    }
}
