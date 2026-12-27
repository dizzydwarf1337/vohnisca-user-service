using Domain.Models.Notifications;

namespace Domain.Interfaces.Notifications;

public interface INotificationRepository : IBaseRepository<Notification>
{
    // What the person sees on the site, and nobody else's.
    IQueryable<Notification> Of(Guid userId);

    // False: there is no such person.
    Task<bool> ReceiveAsync(Guid userId, NotificationRequest request, CancellationToken cancellationToken);

    // ids null: all of them. seenAt: what has changed since the person saw the list stays unread.
    Task MarkReadAsync(Guid userId, IReadOnlyCollection<Guid>? ids, DateTime? seenAt, CancellationToken cancellationToken);

    // False: the person has no such notification.
    Task<bool> MarkUnreadAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    // As they are by default for someone who has changed nothing.
    Task<NotificationSettings> GetSettingsAsync(Guid userId, CancellationToken cancellationToken);

    // Null: there is no such person.
    Task<NotificationSettings?> ChangeSettingsAsync(Guid userId, Action<NotificationSettings> change, CancellationToken cancellationToken);

    // False: the key is nobody's.
    Task<bool> UnsubscribeAsync(Guid mailKey, CancellationToken cancellationToken);

    // The next letter to send, already marked as sent. Null: none is due.
    Task<NotificationLetter?> ClaimLetterAsync(CancellationToken cancellationToken);

    Task LetterSentAsync(NotificationLetter letter, CancellationToken cancellationToken);

    // Certainly not sent: it goes with the next letter.
    Task ReleaseLetterAsync(NotificationLetter letter, CancellationToken cancellationToken);

    Task DeleteOldAsync(CancellationToken cancellationToken);
}
