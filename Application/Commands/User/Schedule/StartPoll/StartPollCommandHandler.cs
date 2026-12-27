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

namespace Application.Commands.User.Schedule.StartPoll;

public class StartPollCommandHandler(IUserData data, CampaignBook book, Herald herald, TimeProvider time) : IRequestHandler<StartPollCommand, Either<Error, Guid>>
{
    public const int OpenAtOnce = 5;

    public async Task<Either<Error, Guid>> Handle(StartPollCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await book.PartyFor(command.AuthorizeData, command.CampaignId, cancellationToken) is not { } party)
            return Refusal.CampaignNotFound;
        var times = command.Times.Select(t => t.UtcDateTime).Distinct().Order().ToList();
        if (times[0] <= now)
            return Refusal.TimesInPast;
        if (command.ClosesAt?.UtcDateTime is { } closes && (closes <= now || closes > times[^1]))
            return Refusal.ClosesTooLate;
        if (await data.SessionPolls.CountAsync(p => p.CampaignId == party.CampaignId && p.State == PollState.Open && p.Options.Any(o => o.StartsAt > now), cancellationToken) >= OpenAtOnce)
            return Refusal.TooManyPolls;

        var poll = new SessionPoll
        {
            CampaignId = party.CampaignId, StartedBy = userId, Title = command.Title?.Trim() ?? "", Notes = command.Notes?.Trim() ?? "",
            Minutes = command.Minutes, TimeZone = command.TimeZone, CreatedAt = now, ClosesAt = command.ClosesAt?.UtcDateTime,
        };
        foreach (var at in times)
        {
            var option = new PollOption { PollId = poll.Id, StartsAt = at };
            option.Votes.Add(new PollVote { OptionId = option.Id, UserId = userId, Kind = VoteKind.Yes });
            poll.Options.Add(option);
        }
        data.SessionPolls.Add(poll);
        await data.Plan(poll, now, cancellationToken);

        var members = party.Members.Select(m => m.UserId).ToList();
        await herald.Say(members, poll, party, new Herald.Word(NotificationKind.PollStarted)
        {
            By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken),
        }, cancellationToken);
        herald.Touch(members);
        await herald.Save(cancellationToken);
        return poll.Id;
    }
}
