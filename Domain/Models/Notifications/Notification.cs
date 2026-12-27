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

    public NotificationKind Kind { get; private set; }

    // Who it is about: the one who sent the request, or accepted it.
    public Guid? ActorId { get; private set; }
    public virtual User? Actor { get; private set; }
    
    // What it is about: a planned session or a poll.
    public Guid? SubjectId { get; private set; }

    // What the client's phrase for the kind is filled with.
    public Dictionary<string, string>? Args { get; private set; }

    public Guid? UserId { get; private set; }
    public virtual User? User { get; private set; } = null!;

    // Of the Campaign kind alone, down to MailedAt.
    public string? Code { get; private set; }

    // What the phrase for Code is filled with: the sender's JSON as it came, not the flat strings of Args.
    public string? EventArgs { get; private set; }

    public string? Link { get; private set; }

    public Guid? CampaignId { get; private set; }

    // How many events it stands for. CreatedAt, EventArgs and ActorId are the last one's.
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
        NotificationType type,
        NotificationKind kind = NotificationKind.System,
        Guid? actorId = null,
        Guid? subjectId = null,
        Dictionary<string, string>? args = null)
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
            Type = type,
            Kind = kind,
            ActorId = actorId,
            SubjectId = subjectId,
            Args = args
        };

        return notification;
    }

    public Either<Error, Notification> MarkAsRead()
    {
        if (IsRead || Type == NotificationType.Global)
            return this;

        IsRead = true;
        ReadAt = DateTime.UtcNow;

        return this;
    }

    // Events that follow the first within this time fold into it.
    public static readonly TimeSpan FoldFor = TimeSpan.FromMinutes(10);

    // The time a person has to read it on the site before it is mailed.
    public static readonly TimeSpan MailAfter = TimeSpan.FromMinutes(10);

    public static Notification Of(Guid userId, NotificationRequest request, DateTime now, bool onSite, bool mail) => new()
    {
        UserId = userId,
        Kind = NotificationKind.Campaign,
        // For whoever has no phrase for the code.
        Title = "Campaign news",
        Content = "Something has happened in your campaign.",
        Code = request.Code,
        EventArgs = request.Args,
        Link = request.Link,
        CampaignId = request.CampaignId,
        ActorId = request.ActorId,
        CreatedAt = now,
        FoldUntil = now + FoldFor,
        OnSite = onSite,
        MailDueAt = mail ? now + MailAfter : null,
    };
}
