using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Models.Notifications.Enums;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Jobs;

// The votes are in: those who can settle it are told.
public sealed class PollEndsJob(IUserData data, Herald herald) : IJobHandler
{
    public JobKind Kind => JobKind.PollEnds;

    public async Task Run(Job job, DateTime now, CancellationToken ct)
    {
        var poll = await data.SessionPolls.Include(p => p.Party.Members).Include(p => p.Options).FirstOrDefaultAsync(p => p.Id == job.SubjectId, ct);
        if (poll is null || poll.State != PollState.Open) return;
        await herald.Say(poll.Party.Members.Where(m => m.Rights.HasFlag(ScheduleRights.Polls)).Select(m => m.UserId).ToList(), poll, poll.Party, new Herald.Word(NotificationKind.PollEnded), ct);
        herald.Touch(poll.Party.Members.Select(m => m.UserId));
    }
}
