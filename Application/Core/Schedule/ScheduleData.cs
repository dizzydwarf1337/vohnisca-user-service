using Application.Interfaces.Data;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Domain.Models.Users;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Core.Schedule;

public static class ScheduleData
{
    // Only for a member of its campaign: to anyone else there is no such session.
    public static Task<PlannedSession?> SessionOf(this IUserData data, Guid id, Guid userId, CancellationToken ct)
        => data.PlannedSessions.Include(s => s.Party.Members).Include(s => s.Answers).Include(s => s.Series)
            .FirstOrDefaultAsync(s => s.Id == id && s.Party.Members.Any(m => m.UserId == userId), ct);

    public static Task<SessionPoll?> PollOf(this IUserData data, Guid id, Guid userId, CancellationToken ct)
        => data.SessionPolls.Include(p => p.Party.Members).Include(p => p.Options).ThenInclude(o => o.Votes)
            .FirstOrDefaultAsync(p => p.Id == id && p.Party.Members.Any(m => m.UserId == userId), ct);

    // The session, and with "following" those of its series after it.
    public static async Task<List<PlannedSession>> AndFollowing(this IUserData data, PlannedSession session, bool following, CancellationToken ct)
        => !following || session.SeriesId is null
            ? [session]
            : [session, .. await data.PlannedSessions.Include(s => s.Answers)
                .Where(s => s.SeriesId == session.SeriesId && s.StartsAt > session.StartsAt && s.State == SessionState.Planned)
                .OrderBy(s => s.StartsAt).ToListAsync(ct)];

    public static Task<Dictionary<Guid, User>> PeopleOf(this IUserData data, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var all = ids.Distinct().ToList();
        return data.Users.AsNoTracking().Where(u => all.Contains(u.Id) && u.UserSettings.Status != UserStatus.Deleted).ToDictionaryAsync(u => u.Id, ct);
    }

    // The campaign is no more, nor anything planned in it, once this is saved.
    public static async Task DropParty(this IUserData data, Guid campaignId, CancellationToken ct)
    {
        data.Jobs.RemoveRange(await data.Jobs.Where(j =>
            data.PlannedSessions.Any(s => s.Id == j.SubjectId && s.CampaignId == campaignId)
            || data.SessionSeries.Any(s => s.Id == j.SubjectId && s.CampaignId == campaignId)
            || data.SessionPolls.Any(p => p.Id == j.SubjectId && p.CampaignId == campaignId)).ToListAsync(ct));
        data.Parties.RemoveRange(await data.Parties.Where(p => p.CampaignId == campaignId).ToListAsync(ct));
    }
}
