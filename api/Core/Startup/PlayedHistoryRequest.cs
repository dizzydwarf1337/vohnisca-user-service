using Application.Events;
using Application.Interfaces.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace api.Core.Startup;

// The profile's numbers begin before this service began to count: with none written yet, the session service is asked for
// all it remembers. Asked twice, nothing is counted twice (RecordPlayedSession).
public sealed class PlayedHistoryRequest(IServiceScopeFactory scopes, ILogger<PlayedHistoryRequest> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var data = scope.ServiceProvider.GetRequiredService<IUserData>();
            if (await data.PlayedSessions.AnyAsync(stoppingToken)) return;
            await scope.ServiceProvider.GetRequiredService<IPublishEndpoint>().Publish(new SessionResultsRequestedEvent(DateTime.UtcNow), stoppingToken);
            // Out of the bus outbox.
            await data.SaveChangesAsync(stoppingToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogWarning(e, "The history of sessions wasn't asked for; the next start asks again");
        }
    }
}
