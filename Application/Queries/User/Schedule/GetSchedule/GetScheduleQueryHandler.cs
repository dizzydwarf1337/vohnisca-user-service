using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Schedule.GetSchedule;

public class GetScheduleQueryHandler(IUserData data, CampaignBook book, TimeProvider time) : IRequestHandler<GetScheduleQuery, Either<Error, GetScheduleQuery.Result>>
{
    public async Task<Either<Error, GetScheduleQuery.Result>> Handle(GetScheduleQuery query, CancellationToken cancellationToken)
    {
        await book.Refresh(query.AuthorizeData, cancellationToken);
        var userId = query.AuthorizeData.UserId;
        var now = time.GetUtcNow().UtcDateTime;
        var (from, to) = (query.From.UtcDateTime, query.To.UtcDateTime);

        var parties = await data.Parties.AsNoTracking().Include(p => p.Members).Where(p => p.Members.Any(m => m.UserId == userId)).ToListAsync(cancellationToken);
        var people = await data.PeopleOf(parties.SelectMany(p => p.Members).Select(m => m.UserId), cancellationToken);
        var sessions = await data.PlannedSessions.AsNoTrackingWithIdentityResolution().AsSplitQuery()
            .Include(s => s.Party.Members).Include(s => s.Answers).Include(s => s.Series)
            .Where(s => s.Party.Members.Any(m => m.UserId == userId) && s.StartsAt < to && s.StartsAt.AddMinutes(s.Terms.Minutes) > from)
            .OrderBy(s => s.StartsAt).ThenBy(s => s.Id).ToListAsync(cancellationToken);
        var polls = await data.SessionPolls.AsNoTrackingWithIdentityResolution().AsSplitQuery()
            .Include(p => p.Party.Members).Include(p => p.Options).ThenInclude(o => o.Votes)
            .Where(p => p.Party.Members.Any(m => m.UserId == userId) && p.State == PollState.Open && p.Options.Any(o => o.StartsAt > now))
            .OrderBy(p => p.CreatedAt).ToListAsync(cancellationToken);
        var busy = await data.BusyTimes.AsNoTracking().Where(b => b.UserId == userId && b.From < to && b.To > from)
            .OrderBy(b => b.From).Select(b => new GetScheduleQuery.Busy(b.Id, b.From, b.To, b.Note)).ToArrayAsync(cancellationToken);

        return new GetScheduleQuery.Result(
            parties.OrderBy(p => p.Title, StringComparer.OrdinalIgnoreCase)
                .Select(p => new GetScheduleQuery.Campaign(p.CampaignId, p.Title, p.May(userId, ScheduleRights.Plan), Views.People(p, people).ToArray())).ToArray(),
            await data.ViewsOf(sessions, userId, cancellationToken),
            await data.ViewsOf(polls, userId, now, cancellationToken),
            busy);
    }
}
