using Application.Interfaces.Data;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Core.Schedule;

// Which jobs a session, a series or a poll needs. Said again after every change: the jobs of what was go, those already
// too late are not written.
public static class Agenda
{
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    public static Task Plan(this IUserData data, PlannedSession session, DateTime now, CancellationToken ct) => data.Plan([session], now, ct);

    public static async Task Plan(this IUserData data, IReadOnlyCollection<PlannedSession> sessions, DateTime now, CancellationToken ct)
    {
        var ids = sessions.Select(s => s.Id).ToList();
        var there = (await data.Jobs.Where(j => ids.Contains(j.SubjectId)).ToListAsync(ct)).ToLookup(j => j.SubjectId);
        foreach (var session in sessions)
            Set(data, session.Id, there[session.Id], session.State == SessionState.Planned ? Of(session) : [], now);
    }

    public static async Task Plan(this IUserData data, SessionSeries series, DateTime now, CancellationToken ct)
        => Set(data, series.Id, await data.Jobs.Where(j => j.SubjectId == series.Id).ToListAsync(ct),
            series.Over ? [] : [(JobKind.ExtendSeries, 0, now.AddDays(7))], now);

    public static async Task Plan(this IUserData data, SessionPoll poll, DateTime now, CancellationToken ct)
        => Set(data, poll.Id, await data.Jobs.Where(j => j.SubjectId == poll.Id).ToListAsync(ct),
            poll is { State: PollState.Open, ClosesAt: { } closes } ? [(JobKind.PollEnds, 0, closes)] : [], now);

    private static IEnumerable<(JobKind Kind, int Arg, DateTime DueAt)> Of(PlannedSession session)
    {
        foreach (var minutes in ReminderLeadsExtensions.AllMinutes)
            yield return (JobKind.Remind, minutes, session.StartsAt.AddMinutes(-minutes));
        yield return (JobKind.AskAgain, 0, session.AnswerBy is { } due ? due - Day : session.StartsAt - 2 * Day);
        yield return (JobKind.Tally, 0, session.AnswerBy ?? session.StartsAt - Day);
    }

    // The row of a job that stays is kept: one kind for one subject is unique.
    private static void Set(IUserData data, Guid subject, IEnumerable<Job> there, IEnumerable<(JobKind Kind, int Arg, DateTime DueAt)> wanted, DateTime now)
    {
        var left = there.ToDictionary(j => (j.Kind, j.Arg));
        foreach (var (kind, arg, dueAt) in wanted.Where(w => w.DueAt > now))
            if (left.Remove((kind, arg), out var job)) job.Again(dueAt);
            else data.Jobs.Add(Job.Of(kind, subject, dueAt, arg));
        data.Jobs.RemoveRange(left.Values);
    }
}
