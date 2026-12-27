using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Schedule.Enums;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.Public.GetCalendar;

public class GetCalendarQueryHandler(IUserData data, TimeProvider time) : IRequestHandler<GetCalendarQuery, Either<Error, string>>
{
    public async Task<Either<Error, string>> Handle(GetCalendarQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(query.Key)
            || await data.Users.AsNoTracking().FirstOrDefaultAsync(u => u.CalendarKey == query.Key, cancellationToken) is not { } user
            || user.UserSettings.Status is UserStatus.Deleted or UserStatus.Blocked)
            return Refusal.CalendarNotFound;

        var since = time.GetUtcNow().UtcDateTime.AddDays(-60);
        // Those the user said they won't come to are not in their calendar.
        var sessions = await data.PlannedSessions.AsNoTracking().Include(s => s.Party)
            .Where(s => s.StartsAt > since && s.Party.Members.Any(m => m.UserId == user.Id)
                && !s.Answers.Any(a => a.UserId == user.Id && a.Kind == AnswerKind.NotGoing))
            .OrderBy(s => s.StartsAt).ToListAsync(cancellationToken);
        return ICalendar.Of(sessions, s => s.Party.Title, "Vohnisca");
    }
}
