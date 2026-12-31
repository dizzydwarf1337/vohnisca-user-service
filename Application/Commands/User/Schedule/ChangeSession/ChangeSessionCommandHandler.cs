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
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.ChangeSession;

public class ChangeSessionCommandHandler(IUserData data, Herald herald, TimeProvider time) : IRequestHandler<ChangeSessionCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(ChangeSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = command.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        if (await data.SessionOf(command.Id, userId, cancellationToken) is not { } session)
            return Refusal.SessionNotFound;
        if (!session.Party.May(userId, ScheduleRights.Plan))
            return Refusal.Denied(ScheduleRights.Plan);
        if (session.State == SessionState.Cancelled)
            return Refusal.SessionCancelled;
        // Played may be earlier than its date.
        if (session.State == SessionState.Played || session.StartsAt <= now)
            return Refusal.SessionOver;
        var startsAt = command.StartsAt.UtcDateTime;
        if (startsAt <= now)
            return Refusal.StartsInPast;

        var (was, terms) = (session.StartsAt, command.Terms());
        var sessions = await data.AndFollowing(session, command.Following, cancellationToken);
        var days = DateOnly.FromDateTime(LocalTime.Of(startsAt, command.TimeZone)).DayNumber - DateOnly.FromDateTime(LocalTime.Of(was, session.TimeZone)).DayNumber;
        var clock = TimeOnly.FromDateTime(LocalTime.Of(startsAt, command.TimeZone));
        var moved = new List<PlannedSession>();
        foreach (var each in sessions)
        {
            var at = each == session ? startsAt
                : LocalTime.ToUtc(DateOnly.FromDateTime(LocalTime.Of(each.StartsAt, each.TimeZone)).AddDays(days), clock, command.TimeZone);
            if (each.Change(terms, at, command.TimeZone, userId)) moved.Add(each);
        }
        if (command.Following && session.Series is { } series)
        {
            series.Shift(was, startsAt, terms, command.TimeZone);
            await data.Plan(series, now, cancellationToken);
        }
        await data.Plan(sessions, now, cancellationToken);

        var members = session.Party.Members.Select(m => m.UserId).ToList();
        var by = await data.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        await herald.Forget(session.Id, cancellationToken, NotificationKind.SessionMoved, NotificationKind.SessionChanged);
        await herald.Say(members, session, session.Party, moved.Count > 0
            ? new Herald.Word(NotificationKind.SessionMoved) { By = by, WasAt = was, Dates = moved }
            : new Herald.Word(NotificationKind.SessionChanged) { By = by }, cancellationToken);
        herald.Touch(members);
        await herald.Save(cancellationToken);
        return Unit.Default;
    }
}
