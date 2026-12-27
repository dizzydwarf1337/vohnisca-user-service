using Application.Core.Users;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.GetUserStats;

public class GetUserStatsQueryHandler(IUserData data) : IRequestHandler<GetUserStatsQuery, Either<Error, GetUserStatsQuery.Stats>>
{
    private const int CampaignsShown = 5;

    public async Task<Either<Error, GetUserStatsQuery.Stats>> Handle(GetUserStatsQuery query, CancellationToken cancellationToken)
    {
        var viewer = query.AuthorizeData.UserId;
        var user = await data.Users.AsNoTracking()
            .Where(u => u.Id == query.Id && u.UserSettings.Status == UserStatus.Activated)
            .Select(u => new { u.UserSettings, Friends = u.Friends.Count })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null)
            return Refusal.UserNotFound;
        if (viewer != query.Id)
        {
            if (await data.IsBlocked(viewer, query.Id, cancellationToken))
                return Refusal.UserNotFound;
            if (user.UserSettings.IsPrivate && !await data.AreFriends(viewer, query.Id, cancellationToken))
                return Refusal.UserPrivate;
            if (user.UserSettings.HideStats)
                return Refusal.StatsHidden;
        }

        var played = data.PlayedSessions.AsNoTracking().Where(p => p.UserId == query.Id);
        var total = await played.GroupBy(_ => 1).Select(g => new
        {
            Sessions = g.Count(),
            AsGm = g.Count(p => p.AsGm),
            Minutes = g.Sum(p => p.Minutes),
            Campaigns = g.Select(p => p.CampaignId).Distinct().Count(),
            Dice = g.Sum(p => p.DiceRolled),
            Twenties = g.Sum(p => p.Twenties),
            Ones = g.Sum(p => p.Ones),
            Fights = g.Sum(p => p.Fights),
            First = g.Min(p => p.StartedAt),
            Last = g.Max(p => p.EndedAt),
        }).FirstOrDefaultAsync(cancellationToken);
        var characters = await played.Where(p => p.CharacterId != null).Select(p => p.CharacterId).Distinct().CountAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var since = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var byMonth = await played.Where(p => p.StartedAt >= since)
            .GroupBy(p => new { p.StartedAt.Year, p.StartedAt.Month })
            .Select(g => new GetUserStatsQuery.Month(g.Key.Year, g.Key.Month, g.Count(), g.Sum(p => p.Minutes)))
            .ToListAsync(cancellationToken);
        var months = Enumerable.Range(0, 12).Select(i => since.AddMonths(i))
            .Select(m => byMonth.FirstOrDefault(x => x.Year == m.Year && x.Number == m.Month) ?? new GetUserStatsQuery.Month(m.Year, m.Month, 0, 0))
            .ToArray();

        GetUserStatsQuery.Campaign[]? campaigns = null;
        if (viewer == query.Id || !user.UserSettings.HideCampaigns)
        {
            var recent = await played.GroupBy(p => p.CampaignId)
                .Select(g => new { Id = g.Key, Sessions = g.Count(), Minutes = g.Sum(p => p.Minutes), Last = g.Max(p => p.EndedAt) })
                .OrderByDescending(c => c.Last).Take(CampaignsShown).ToListAsync(cancellationToken);
            var ids = recent.Select(c => c.Id).ToList();
            // A campaign renamed since is called as it was last time.
            var titles = (await played.Where(p => ids.Contains(p.CampaignId)).Select(p => new { p.CampaignId, p.CampaignTitle, p.EndedAt }).ToListAsync(cancellationToken))
                .GroupBy(p => p.CampaignId).ToDictionary(g => g.Key, g => g.MaxBy(p => p.EndedAt)!.CampaignTitle);
            campaigns = recent.Select(c => new GetUserStatsQuery.Campaign(c.Id, titles[c.Id], c.Sessions, c.Minutes, c.Last)).ToArray();
        }

        return new GetUserStatsQuery.Stats(
            total?.Sessions ?? 0, total?.AsGm ?? 0, (total?.Sessions ?? 0) - (total?.AsGm ?? 0), total?.Minutes ?? 0,
            total?.Campaigns ?? 0, characters, total?.Dice ?? 0, total?.Twenties ?? 0, total?.Ones ?? 0, total?.Fights ?? 0,
            user.Friends, total?.First, total?.Last, months, campaigns);
    }
}
