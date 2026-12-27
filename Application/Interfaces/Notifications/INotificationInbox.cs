using Domain.Models.Notifications;

namespace Application.Interfaces.Notifications;

// The news a person is told of by notification.requested and the letters about them: what has to be done under a lock or in one
// statement, or events that come together would undo each other.
public interface INotificationInbox
{
    Task<NotificationReceipt> ReceiveAsync(Guid userId, NotificationRequest request, CancellationToken cancellationToken);

    // Null: there is no such person.
    Task<NotificationSettings?> ChangeSettingsAsync(Guid userId, Action<NotificationSettings> change, CancellationToken cancellationToken);

    // The next letter to send, already marked as sent. Null: none is due.
    Task<NotificationLetter?> ClaimLetterAsync(CancellationToken cancellationToken);

    Task LetterSentAsync(NotificationLetter letter, CancellationToken cancellationToken);

    // Certainly not sent: it goes with the next letter.
    Task ReleaseLetterAsync(NotificationLetter letter, CancellationToken cancellationToken);

    Task DeleteOldAsync(CancellationToken cancellationToken);
}
