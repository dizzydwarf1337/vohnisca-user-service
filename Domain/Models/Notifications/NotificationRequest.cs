namespace Domain.Models.Notifications;

// Args: the JSON object as it came. Mail: the sender asks for a letter and letters are on.
public record NotificationRequest(string EventId, string Code, string Args, string? Link, Guid? CampaignId, Guid? ActorId, bool Mail);

// HasProfile false: there is no such person. Shown: what their open pages are to be told of, with its actor; null: nothing.
public record NotificationReceipt(bool HasProfile, Notification? Shown = null);

// What goes to one person in one letter. Language null: the site hasn't told it yet, the letter is in English.
public record NotificationLetter(Guid UserId, string Email, string? Language, Guid MailKey, IReadOnlyList<Notification> Items);
