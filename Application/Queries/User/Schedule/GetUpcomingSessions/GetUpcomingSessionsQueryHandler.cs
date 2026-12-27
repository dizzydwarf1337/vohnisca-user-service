using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Schedule.GetUpcomingSessions;

public class GetUpcomingSessionsQueryHandler(IUserData data, CampaignBook book, TimeProvider time)
    : IRequestHandler<GetUpcomingSessionsQuery, Either<Error, SessionView[]>>
{
    public async Task<Either<Error, SessionView[]>> Handle(GetUpcomingSessionsQuery query, CancellationToken cancellationToken)
    {
        await book.Refresh(query.AuthorizeData, cancellationToken);
        var userId = query.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        var sessions = await data.PlannedSessions.AsNoTrackingWithIdentityResolution().AsSplitQuery()
            .Include(s => s.Party.Members).Include(s => s.Answers).Include(s => s.Series)
            .Where(s => s.Party.Members.Any(m => m.UserId == userId) && s.State == SessionState.Planned
                && s.StartsAt.AddMinutes(s.Terms.Minutes) > now && (query.CampaignId == null || s.CampaignId == query.CampaignId))
            .OrderBy(s => s.StartsAt).ThenBy(s => s.Id).Take(query.Take).ToListAsync(cancellationToken);
        return await data.ViewsOf(sessions, userId, cancellationToken);
    }
}
