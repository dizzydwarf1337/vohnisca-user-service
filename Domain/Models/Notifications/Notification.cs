using Domain.Models.Notifications.Enums;
using Domain.Models.Users;
using LanguageExt;
using LanguageExt.Common;

namespace Domain.Models.Notifications;

public class Notification
{
    private Notification() { }
    
    public Guid Id { get; private set; } = Guid.NewGuid();
    
    public string Title { get; private set; } = string.Empty;
    
    public string Content { get; private set; } = string.Empty;

    public bool IsRead { get; private set; }
    
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    
    public DateTime? ReadAt { get; private set; }
    
    public NotificationType Type { get; private set; }
    
    public Guid? UserId { get; private set; }
    public virtual User? User { get; private set; } = null!;

    // Null: one of the old kind, with its text in Title and Content.
    public string? Code { get; private set; }

    public string Args { get; private set; } = "{}";

    public string? Link { get; private set; }

    public Guid? CampaignId { get; private set; }

    public Guid? ActorId { get; private set; }

    // How many events it stands for. CreatedAt, Args and ActorId are the last one's.
    public int Count { get; private set; } = 1;

    public DateTime? FoldUntil { get; private set; }

    // False: the kind is switched off on the site and is here only to be mailed.
    public bool OnSite { get; private set; } = true;

    // Null: there will be no letter.
    public DateTime? MailDueAt { get; private set; }

    // Set before the letter goes (ClaimLetterAsync).
    public DateTime? MailedAt { get; private set; }

    public static Either<Error, Notification> Create(
        Guid? userId,
        string title,
        string content,
        NotificationType type)
    {
        if (userId.HasValue && type == NotificationType.Global)
            return Error.New("Global notifications can't have user");
        if (!userId.HasValue && type != NotificationType.Global)
            return Error.New("Invalid user id");
        if (string.IsNullOrWhiteSpace(title) || title.Length > 100)
            return Error.New("Title is empty or contains more than 100 characters");
        if (string.IsNullOrWhiteSpace(content) || content.Length > 500)
            return Error.New("Content is empty or contains more than 500 characters");

        var notification = new Notification
        {
            UserId = userId,
            Title = title,
            Content = content,
            Type = type
        };

        return notification;
    }

    // Events that follow the first within this time fold into it.
    public static readonly TimeSpan FoldFor = TimeSpan.FromMinutes(10);

    // The time a person has to read it on the site before it is mailed.
    public static readonly TimeSpan MailAfter = TimeSpan.FromMinutes(10);

    public static Notification Of(Guid userId, NotificationRequest request, DateTime now, bool onSite, bool mail) => new()
    {
        UserId = userId,
        Code = request.Code,
        Args = request.Args,
        Link = request.Link,
        CampaignId = request.CampaignId,
        ActorId = request.ActorId,
        CreatedAt = now,
        FoldUntil = now + FoldFor,
        OnSite = onSite,
        MailDueAt = mail ? now + MailAfter : null,
    };
}
