using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Jobs;

// Everyone who hasn't refused and wants to be reminded so long before.
public sealed class RemindJob(IUserData data, Herald herald) : IJobHandler
{
    public JobKind Kind => JobKind.Remind;

    public async Task Run(Job job, DateTime now, CancellationToken ct)
    {
        var session = await data.PlannedSessions.Include(s => s.Party.Members).Include(s => s.Answers).FirstOrDefaultAsync(s => s.Id == job.SubjectId, ct);
        if (session is null || session.State != SessionState.Planned || session.StartsAt <= now) return;
        // The service was away too long: the next reminder, nearer to the start, says it better.
        if (now - job.DueAt > TimeSpan.FromMinutes(job.Arg / 2.0)) return;

        var coming = session.Party.Members.Select(m => m.UserId).Where(id => session.Answers.All(a => a.UserId != id || a.Kind != AnswerKind.NotGoing));
        var wanting = (await data.PeopleOf(coming, ct)).Values.Where(u => u.UserSettings.ReminderLeads.Minutes().Contains(job.Arg)).Select(u => u.Id).ToList();
        await herald.Forget(session.Id, ct, NotificationKind.SessionReminder);
        await herald.Say(wanting, session, session.Party, new Herald.Word(NotificationKind.SessionReminder), ct);
    }
}
