using Application.Core.Schedule;
using Application.Jobs;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Persistence.Database;

namespace Persistence.Jobs;

// Takes the jobs whose time has come, one by one. A job is locked while it runs, and the others skip it (SKIP LOCKED), so
// several instances share the work and none does it twice; one that dies half way leaves the job as it was.
public sealed class JobRunner(IServiceScopeFactory scopes, TimeProvider time, ILogger<JobRunner> logger)
{
    public async Task<int> RunDue(CancellationToken ct)
    {
        var done = 0;
        while (!ct.IsCancellationRequested && await RunNext(ct)) done++;
        return done;
    }

    // Written once, whichever instance starts first.
    public async Task Prepare(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<VohniscaDbContext>();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Jobs" ("Id", "Kind", "SubjectId", "Arg", "DueAt", "Attempts")
            VALUES ({Guid.NewGuid()}, {(int)JobKind.Sweep}, {Guid.Empty}, 0, {Now}, 0) ON CONFLICT DO NOTHING
            """, ct);
    }

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    private async Task<bool> RunNext(CancellationToken ct)
    {
        Job? taken = null;
        await using var outer = scopes.CreateAsyncScope();
        try
        {
            // The whole of it again after a lost connection, with nothing left of the first try.
            return await outer.ServiceProvider.GetRequiredService<VohniscaDbContext>().Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<VohniscaDbContext>();
                await using var transaction = await db.Database.BeginTransactionAsync(ct);
                taken = (await db.Jobs.FromSql($"""
                    SELECT * FROM "Jobs" WHERE "DoneAt" IS NULL AND "Attempts" < {Job.MaxAttempts} AND "DueAt" <= {Now}
                    ORDER BY "DueAt" LIMIT 1 FOR UPDATE SKIP LOCKED
                    """).ToListAsync(ct)).SingleOrDefault();
                if (taken is null) return false;

                var due = taken.DueAt;
                await scope.ServiceProvider.GetServices<IJobHandler>().Single(h => h.Kind == taken.Kind).Run(taken, Now, ct);
                // One that repeats has given itself another time.
                if (taken.DueAt == due) taken.DoneAt = Now;
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                await scope.ServiceProvider.GetRequiredService<Herald>().Tell();
                return true;
            });
        }
        catch (Exception e) when (taken is not null && !ct.IsCancellationRequested)
        {
            logger.LogError(e, "The job {Kind} of {Subject} failed, attempt {Attempt}", taken.Kind, taken.SubjectId, taken.Attempts + 1);
            await Failed(taken.Id, e.Message, ct);
            return true;
        }
    }

    private async Task Failed(Guid id, string error, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<VohniscaDbContext>();
        if (await db.Jobs.FirstOrDefaultAsync(j => j.Id == id, ct) is not { } job) return;
        job.Failed(error, Now);
        await db.SaveChangesAsync(ct);
    }
}
