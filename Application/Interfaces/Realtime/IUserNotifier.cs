using Application.Queries.User.Chats;
using Application.Queries.User.Notifications.GetNotifications;

namespace Application.Interfaces.Realtime;

// Tells the user's open pages at once. Whoever isn't connected reads the same from the queries later, so a failure
// here is no failure of the command.
public interface IUserNotifier
{
    Task Notified(Guid userId, GetNotificationsQuery.Item notification);
    // To both: the sender may have it open in another tab.
    Task MessageReceived(Guid userId, ChatMessage message);
    Task MessageDeleted(Guid userId, Guid chatId, Guid messageId);
    // By is the one who read it: the other's messages are seen, their own unread ones are gone.
    Task ChatRead(Guid userId, Guid chatId, Guid by);
    // The friends, the requests or who is blocked have changed.
    Task FriendsChanged(params Guid[] userIds);
    // A session or a poll of theirs, or an answer to one.
    Task ScheduleChanged(IReadOnlyCollection<Guid> userIds);
}
