using Application.Core.Mediatr.Requests;
using LanguageExt;

namespace Application.Commands.User.Notifications.MarkAsRead;

public class MarkAsReadNotificationCommand : UserRequest<Unit>
{
    // Either these or all of them.
    public List<Guid>? Ids { get; set; }

    public bool All { get; set; }

    // CreatedAt of the newest one the person has been shown: what has come or been added to since stays unread.
    public DateTime? SeenAt { get; set; }
}
