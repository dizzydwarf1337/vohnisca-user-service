using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Persistence.Jobs;

public sealed class JobsService(JobRunner runner, ILogger<JobsService> logger) : BackgroundService
{
    // A reminder may be so much late.
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(20);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every);
        var prepared = false;
        do
        {
            try
            {
                if (!prepared) await runner.Prepare(stoppingToken);
                prepared = true;
                await runner.RunDue(stoppingToken);
            }
            // The database is away: the jobs wait in it.
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "The jobs couldn't be read; they are tried again in {Every}", Every);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
