using Application.Core.Mediatr.Requests;

namespace Application.Queries.User.Notifications.UnreadCount;

public class UnreadCountQuery : UserRequest<UnreadCountQuery.Result>
{
    // The language the site is shown in: the letters go in it. Asked here, for this is what every page asks.
    public string? Locale { get; set; }

    public record Result(int Unread);
}
