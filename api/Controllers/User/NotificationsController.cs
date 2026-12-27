using Application.Commands.User.Notifications.MarkAllAsRead;
using Application.Commands.User.Notifications.MarkAsRead;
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
}
