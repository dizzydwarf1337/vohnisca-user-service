using System.Text.Json;
using MassTransit;

namespace Application.Consumers.Notifications.NotificationRequested;

// Args: any JSON. A sender in PHP says "no args" with a list.
[EntityName("notification.requested")]
public record NotificationRequestedEvent(
    string? EventId,
    IReadOnlyList<Guid>? Recipients,
    string? Code,
    JsonElement Args,
    string? Link,
    Guid? CampaignId,
    Guid? ActorId,
    bool Email);
