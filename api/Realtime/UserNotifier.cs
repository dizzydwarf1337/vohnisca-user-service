using Application.Interfaces.Realtime;
using Application.Queries.User.Chats;
using Application.Queries.User.Notifications.GetNotifications;
using Microsoft.AspNetCore.SignalR;

namespace api.Realtime;

public sealed class UserNotifier(IHubContext<UserHub> hub, ILogger<UserNotifier> logger) : IUserNotifier
{
    public Task Notified(Guid userId, GetNotificationsQuery.Item notification) => Send([userId], nameof(Notified), notification);
    public Task MessageReceived(Guid userId, ChatMessage message) => Send([userId], nameof(MessageReceived), message);
    public Task MessageDeleted(Guid userId, Guid chatId, Guid messageId) => Send([userId], nameof(MessageDeleted), chatId, messageId);
    public Task ChatRead(Guid userId, Guid chatId, Guid by) => Send([userId], nameof(ChatRead), chatId, by);
    public Task FriendsChanged(params Guid[] userIds) => Send(userIds, nameof(FriendsChanged));

    public Task ScheduleChanged(IReadOnlyCollection<Guid> userIds) => Send([.. userIds], nameof(ScheduleChanged));

    private async Task Send(Guid[] users, string method, params object?[] args)
    {
        try
        {
            await hub.Clients.Users(users.Select(u => u.ToString()).ToList()).SendCoreAsync(method, args);
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "{Method} wasn't told", method);
        }
    }
}
