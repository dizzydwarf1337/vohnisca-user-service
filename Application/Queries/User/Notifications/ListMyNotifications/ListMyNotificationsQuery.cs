using System.Text.Json;
using Application.Core.Mediatr.Requests;
using Application.Core.Responses;

namespace Application.Queries.User.Notifications.ListMyNotifications;

public class ListMyNotificationsQuery : UserRequest<PaginationResponse<ListMyNotificationsQuery.Item>>
{
    public int Page { get; set; } = 1;

    public bool UnreadOnly { get; set; }

    // Count: how many events of one kind it stands for; the args, the actor and the time are the last one's.
    public record Item(
        Guid Id,
        string Code,
        JsonElement Args,
        string? Link,
        Guid? CampaignId,
        Guid? ActorId,
        int Count,
        DateTime CreatedAt,
        DateTime? ReadAt);
}
