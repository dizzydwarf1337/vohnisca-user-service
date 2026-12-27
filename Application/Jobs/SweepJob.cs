using Application.Interfaces.Data;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Jobs;

// Once a day: jobs done long ago and busy times long over.
public sealed class SweepJob(IUserData data) : IJobHandler
{
    public JobKind Kind => JobKind.Sweep;

    public async Task Run(Job job, DateTime now, CancellationToken ct)
    {
        await data.Jobs.Where(j => j.DoneAt < now.AddDays(-7)).ExecuteDeleteAsync(ct);
        await data.BusyTimes.Where(b => b.To < now.AddDays(-90)).ExecuteDeleteAsync(ct);
        job.Again(now.AddDays(1));
    }
}
