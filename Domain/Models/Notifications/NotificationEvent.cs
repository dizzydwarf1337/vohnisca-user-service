namespace Domain.Models.Notifications;

// An event that has reached this person. Not a column of the notification: several events fold into one, and a kind switched off leaves none.
public class NotificationEvent
{
    private NotificationEvent() { }

    public NotificationEvent(string eventId, Guid userId, DateTime receivedAt)
        => (EventId, UserId, ReceivedAt) = (eventId, userId, receivedAt);

    public string EventId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTime ReceivedAt { get; private set; }
}
