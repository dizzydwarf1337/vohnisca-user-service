using Application.Commands.User.Notifications.MarkAllAsRead;
using Application.Commands.User.Notifications.MarkAsRead;
using Application.Commands.User.Notifications.SetNotificationSettings;
using Application.Commands.User.Notifications.UnsubscribeFromMail;
using Application.Queries.User.Notifications.GetNotificationSettings;
using Application.Queries.User.Notifications.GetNotifications;
using MediatR;

namespace api.Controllers.User;

public class NotificationsController(IMediator mediator) : BaseController(mediator)
{
    public async Task<object> GetNotifications(GetNotificationsQuery request)
        => await HandleRpcResponse(request);

    public async Task<object> MarkNotificationAsRead(MarkAsReadNotificationCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> MarkAllNotificationsAsRead()
        => await HandleRpcResponse(new MarkAllNotificationsAsReadCommand());

    public async Task<object> GetNotificationSettings()
        => await HandleRpcResponse(new GetNotificationSettingsQuery());

    public async Task<object> SetNotificationSettings(SetNotificationSettingsCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> UnsubscribeFromMail(UnsubscribeFromMailCommand request)
        => await HandleRpcResponse(request);
}
