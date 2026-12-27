namespace Domain.Models.Notifications;

// Args: the JSON object as it came. Mail: the sender asks for a letter and letters are on.
public record NotificationRequest(string EventId, string Code, string Args, string? Link, Guid? CampaignId, Guid? ActorId, bool Mail);

// What goes to one person in one letter.
public record NotificationLetter(Guid UserId, string Email, string? Language, Guid MailKey, IReadOnlyList<Notification> Items);
