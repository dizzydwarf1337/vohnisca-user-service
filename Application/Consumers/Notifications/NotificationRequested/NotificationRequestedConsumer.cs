using System.Text.Json;
using Application.Core.Notifications;
using Application.Core.Users;
using Application.Interfaces.Notifications;
using Application.Interfaces.Realtime;
using Domain.Models.Notifications;
using MassTransit;
using Serilog;

namespace Application.Consumers.Notifications.NotificationRequested;

// Not through MediatR: ExceptionBehavior turns a failure into an answer, and here it has to reach the bus, which delivers the message again.
public class NotificationRequestedConsumer(INotificationInbox inbox, NotificationMail mail, IUserNotifier notifier)
    : IConsumer<NotificationRequestedEvent>
{
    public async Task Consume(ConsumeContext<NotificationRequestedEvent> context)
    {
        var message = context.Message;
        if (message.EventId is not { Length: > 0 and <= 100 } eventId || message.Code is not { Length: > 0 and <= 100 } code || message.Recipients is null)
            throw new InvalidDataException("notification.requested has no eventId, code or recipients, or they are too long.");

        var request = new NotificationRequest(
            eventId, code,
            message.Args.ValueKind == JsonValueKind.Object ? message.Args.GetRawText() : "{}",
            Path(message.Link), message.CampaignId, message.ActorId, message.Email && mail.Enabled);

        // Each on their own: delivered again after a failure halfway, the message is new only to the rest.
        foreach (var userId in message.Recipients.Distinct())
        {
            var receipt = await inbox.ReceiveAsync(userId, request, context.CancellationToken);
            if (receipt.Shown is { } shown) await notifier.Notified(userId, shown.ToItem(shown.Actor));
            if (!receipt.HasProfile) Log.Warning("[MassTransit] A recipient of a notification {Code} has no profile", code);
        }
    }

    // A path of the site only: "//host" and "/\host" lead a browser away from it.
    private static string? Path(string? link)
        => link is { Length: <= 500 } && link.StartsWith('/') && !link.StartsWith("//") && !link.StartsWith("/\\") ? link : null;
}
