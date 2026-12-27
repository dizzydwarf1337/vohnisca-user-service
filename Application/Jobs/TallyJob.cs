using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Jobs;

// A letter only when the game may not take place: too few come, or somebody never answered.
public sealed class TallyJob(IUserData data, Herald herald) : IJobHandler
{
    public JobKind Kind => JobKind.Tally;

    public async Task Run(Job job, DateTime now, CancellationToken ct)
    {
        var session = await data.PlannedSessions.Include(s => s.Party.Members).Include(s => s.Answers).FirstOrDefaultAsync(s => s.Id == job.SubjectId, ct);
        if (session is null || session.State != SessionState.Planned || session.StartsAt <= now) return;
        var tally = Tally.Of(session, session.Party);
        var planners = session.Party.Members.Where(m => m.Role == MemberRole.Master || (m.UserId == session.PlannedBy && m.Rights != ScheduleRights.None)).Select(m => m.UserId);
        await herald.Say(planners.ToList(), session, session.Party, new Herald.Word(NotificationKind.SessionTally)
        {
            Letter = tally.Going < session.Terms.MinPlayers || tally.Silent > 0,
        }, ct);
    }
}
