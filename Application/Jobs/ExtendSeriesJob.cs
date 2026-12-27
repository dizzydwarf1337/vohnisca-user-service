using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Jobs;

// Every week, until the series is over. Nobody is told: the calendar only gets longer at its far end.
public sealed class ExtendSeriesJob(IUserData data, Herald herald) : IJobHandler
{
    public JobKind Kind => JobKind.ExtendSeries;

    public async Task Run(Job job, DateTime now, CancellationToken ct)
    {
        var series = await data.SessionSeries.Include(s => s.Party.Members).FirstOrDefaultAsync(s => s.Id == job.SubjectId, ct);
        if (series is null) return;
        var sessions = series.Write(now);
        if (series.Party.Member(series.PlannedBy) is not null)
            foreach (var session in sessions)
                session.Answer(series.PlannedBy, AnswerKind.Going, null, now);
        data.PlannedSessions.AddRange(sessions);
        await data.Plan(sessions, now, ct);
        if (sessions.Count > 0) herald.Touch(series.Party.Members.Select(m => m.UserId));
        if (!series.Over) job.Again(now.AddDays(7));
    }
}
