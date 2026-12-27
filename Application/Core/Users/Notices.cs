using System.Text.Json;
using Application.Interfaces.Data;
using Application.Queries.User.Notifications.GetNotifications;
using Domain.Models.Notifications;
using Domain.Models.Notifications.Enums;
using Domain.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace Application.Core.Users;

// The notifications of friend requests. Their English text is for whoever has no phrase for the kind.
public static class Notices
{
    public static Notification? OfRequest(User to, User from) => to.UserSettings.NotifyFriendRequests
        ? Of(to, from, NotificationKind.FriendRequest, "New friend request", $"{from.UserName} wants to be your friend.")
        : null;

    public static Notification? OfAcceptance(User to, User by) => to.UserSettings.NotifyFriendAccepted
        ? Of(to, by, NotificationKind.FriendAccepted, "Friend request accepted", $"{by.UserName} is your friend now.")
        : null;

    private static Notification? Of(User to, User actor, NotificationKind kind, string title, string content)
        => Notification.Create(to.Id, title, content, NotificationType.Individual, kind, actor.Id).Match<Notification?>(n => n, _ => null!);

    // The request is decided or withdrawn: its notification asks for nothing any more.
    public static async Task ForgetRequest(this IUserData data, Guid sentBy, Guid sentTo, CancellationToken ct)
        => data.Notifications.RemoveRange(await data.Notifications
            .Where(n => n.UserId == sentTo && n.ActorId == sentBy && n.Kind == NotificationKind.FriendRequest)
            .ToListAsync(ct));

    public static GetNotificationsQuery.Item ToItem(this Notification n, User? actor) => new(
        n.Id, n.Kind, n.Title, n.Content, n.IsRead, n.CreatedAt,
        actor is null ? null : new GetNotificationsQuery.Person(actor.Id, actor.UserName, actor.ProfilePicturePath),
        n.SubjectId, n.Args,
        n.Code, n.EventArgs is null ? null : JsonSerializer.Deserialize<JsonElement>(n.EventArgs), n.Link, n.CampaignId, n.Count);
}
