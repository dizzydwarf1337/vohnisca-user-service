using Application.Commands.User.Notifications.MarkAsRead;
using Application.Commands.User.Notifications.SetNotificationSettings;
using Application.Commands.User.Notifications.UnsubscribeFromMail;
using Application.Queries.User.Notifications.GetNotificationSettings;
using Application.Queries.User.Notifications.ListMyNotifications;
using Application.Queries.User.Notifications.UnreadCount;
using MediatR;

namespace api.Controllers.User;

public class NotificationController : BaseController
{
    public NotificationController(IMediator mediator) : base(mediator)
    {
    }

    public async Task<object> ListMyNotifications(ListMyNotificationsQuery request)
        => await HandleRpcResponse(request);

    public async Task<object> UnreadCount(UnreadCountQuery request)
        => await HandleRpcResponse(request);

    public async Task<object> MarkRead(MarkAsReadNotificationCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> GetNotificationSettings()
        => await HandleRpcResponse(new GetNotificationSettingsQuery());

    public async Task<object> SetNotificationSettings(SetNotificationSettingsCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> UnsubscribeFromMail(UnsubscribeFromMailCommand request)
        => await HandleRpcResponse(request);
}
