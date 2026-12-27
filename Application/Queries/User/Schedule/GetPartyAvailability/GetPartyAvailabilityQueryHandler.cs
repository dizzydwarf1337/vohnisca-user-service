using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Schedule.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Schedule.GetPartyAvailability;

public class GetPartyAvailabilityQueryHandler(IUserData data, CampaignBook book)
    : IRequestHandler<GetPartyAvailabilityQuery, Either<Error, GetPartyAvailabilityQuery.Member[]>>
{
    public async Task<Either<Error, GetPartyAvailabilityQuery.Member[]>> Handle(GetPartyAvailabilityQuery query, CancellationToken cancellationToken)
    {
        if (await book.PartyFor(query.AuthorizeData, query.CampaignId, cancellationToken) is not { } party)
            return Refusal.CampaignNotFound;
        var ids = party.Members.Select(m => m.UserId).ToList();
        var (from, to) = (query.From.UtcDateTime, query.To.UtcDateTime);

        var marked = await data.BusyTimes.AsNoTracking().Where(b => ids.Contains(b.UserId) && b.From < to && b.To > from)
            .Select(b => new { b.UserId, b.From, b.To }).ToListAsync(cancellationToken);
        var elsewhere = await data.PlannedSessions.AsNoTracking()
            .Where(s => s.CampaignId != query.CampaignId && s.State == SessionState.Planned && s.StartsAt < to && s.StartsAt.AddMinutes(s.Terms.Minutes) > from)
            .SelectMany(s => s.Answers.Where(a => a.Kind == AnswerKind.Going && ids.Contains(a.UserId)),
                (s, a) => new { a.UserId, From = s.StartsAt, To = s.StartsAt.AddMinutes(s.Terms.Minutes) }).ToListAsync(cancellationToken);

        var spans = marked.Concat(elsewhere).ToLookup(b => b.UserId, b => new GetPartyAvailabilityQuery.Span(b.From, b.To));
        return party.Members.Select(m => new GetPartyAvailabilityQuery.Member(m.UserId, m.Role, spans[m.UserId].OrderBy(s => s.From).ToArray())).ToArray();
    }
}
