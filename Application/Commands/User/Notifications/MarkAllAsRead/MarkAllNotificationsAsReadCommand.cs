using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Notifications.MarkAllAsRead;

public class MarkAllNotificationsAsReadCommand : UserRequest<Unit>;
