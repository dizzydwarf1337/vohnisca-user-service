using Application.Interfaces.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace api.Realtime;

// Clients connect once (app-wide) and receive, by user, what IUserNotifier tells (UserNotifier): Notified, MessageReceived,
// MessageDeleted, ChatRead, FriendsChanged, ScheduleChanged. Everything is sent through the gateway's REST endpoints; the connection
// itself is what makes a person online.
[Authorize]
public sealed class UserHub(UserPresence presence, IUserData data) : Hub
{
    public const string Path = "/hubs/user";

    public override async Task OnConnectedAsync()
    {
        if (Guid.TryParse(Context.UserIdentifier, out var userId))
        {
            presence.Connected(userId);
            await UserPresence.Seen(data, [userId], Context.ConnectionAborted);
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Guid.TryParse(Context.UserIdentifier, out var userId))
        {
            presence.Disconnected(userId);
            await UserPresence.Seen(data, [userId], CancellationToken.None);
        }
        await base.OnDisconnectedAsync(exception);
    }
}
