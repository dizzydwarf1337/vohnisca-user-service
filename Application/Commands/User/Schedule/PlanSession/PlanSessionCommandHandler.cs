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

namespace Application.Commands.User.Schedule.PlanSession;

public class PlanSessionCommandHandler(IUserData data, CampaignBook book, Herald herald, TimeProvider time) : IRequestHandler<PlanSessionCommand, Either<Error, Guid>>
{
    public async Task<Either<Error, Guid>> Handle(PlanSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await book.PartyFor(command.AuthorizeData, command.CampaignId, cancellationToken) is not { } party)
            return Refusal.CampaignNotFound;
        if (!party.May(userId, ScheduleRights.Plan))
            return Refusal.Denied(ScheduleRights.Plan);
        var startsAt = command.StartsAt.UtcDateTime;
        if (startsAt <= now)
            return Refusal.StartsInPast;

        List<PlannedSession> sessions;
        if (command.Repeat is { } rule)
        {
            var series = SessionSeries.Of(party.CampaignId, userId, command.Terms(), startsAt, command.TimeZone,
                rule.Kind, rule.Every, rule.Kind == RepeatKind.Weekly ? rule.Days : null, rule.Until, rule.Count);
            sessions = series.Write(now);
            // It ends before it begins.
            if (sessions.Count == 0)
                return Refusal.StartsInPast;
            data.SessionSeries.Add(series);
            await data.Plan(series, now, cancellationToken);
        }
        else sessions = [PlannedSession.Of(party.CampaignId, userId, command.Terms(), startsAt, command.TimeZone, now)];
        sessions[0].SetPlan(command.PlanId);

        // Whoever plans it comes to it.
        foreach (var session in sessions)
            session.Answer(userId, AnswerKind.Going, null, now);
        data.PlannedSessions.AddRange(sessions);
        await data.Plan(sessions, now, cancellationToken);

        var members = party.Members.Select(m => m.UserId).ToList();
        await herald.Say(members, sessions[0], party, new Herald.Word(NotificationKind.SessionPlanned)
        {
            By = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken), Dates = sessions,
        }, cancellationToken);
        herald.Touch(members);
        await herald.Save(cancellationToken);
        return sessions[0].Id;
    }
}
