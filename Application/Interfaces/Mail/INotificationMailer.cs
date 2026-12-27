using Domain.Models.Notifications;

namespace Application.Interfaces.Mail;

public enum MailOutcome
{
    Sent,

    // Certainly not sent, and worth another try.
    NotSent,

    // Refused for good, or there is no knowing whether it went: it is not sent again.
    Lost,
}

public interface INotificationMailer
{
    Task<MailOutcome> SendAsync(NotificationLetter letter);
}
