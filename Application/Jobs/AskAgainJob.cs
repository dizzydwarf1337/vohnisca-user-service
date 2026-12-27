using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Jobs;

public sealed class AskAgainJob(IUserData data, Herald herald) : IJobHandler
{
    public JobKind Kind => JobKind.AskAgain;

    public async Task Run(Job job, DateTime now, CancellationToken ct)
    {
        var session = await data.PlannedSessions.Include(s => s.Party.Members).Include(s => s.Answers).FirstOrDefaultAsync(s => s.Id == job.SubjectId, ct);
        if (session is null || session.State != SessionState.Planned || (session.AnswerBy ?? session.StartsAt) <= now) return;
        await herald.Forget(session.Id, ct, NotificationKind.SessionUnanswered);
        await herald.Say(Tally.Unanswered(session, session.Party).ToList(), session, session.Party, new Herald.Word(NotificationKind.SessionUnanswered), ct);
    }
}
