using System.Collections.Concurrent;
using Application.Core.Users;
using Application.Interfaces.Data;
using Microsoft.EntityFrameworkCore;

namespace api.Realtime;

// Who is connected to this instance: while they are, their "last seen" is kept fresh (Presence).
public sealed class UserPresence(IServiceScopeFactory scopes, ILogger<UserPresence> logger) : BackgroundService
{
    // How many pages each has open.
    private readonly ConcurrentDictionary<Guid, int> _connections = new();

    public void Connected(Guid userId) => _connections.AddOrUpdate(userId, 1, (_, count) => count + 1);

    public void Disconnected(Guid userId)
    {
        if (_connections.AddOrUpdate(userId, 0, (_, count) => count - 1) <= 0)
            // Only while it is still nobody: another page may have come in between.
            _connections.TryRemove(new KeyValuePair<Guid, int>(userId, 0));
    }

    public static Task<int> Seen(IUserData data, IReadOnlyCollection<Guid> users, CancellationToken ct)
        => data.Users.Where(u => users.Contains(u.Id)).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSeenAt, DateTime.UtcNow), ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var beat = new PeriodicTimer(Presence.Beat);
        while (await beat.WaitForNextTickAsync(stoppingToken))
        {
            if (_connections.IsEmpty) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await Seen(scope.ServiceProvider.GetRequiredService<IUserData>(), _connections.Keys.ToList(), stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "Presence wasn't written; the next beat writes it");
            }
        }
    }
}
