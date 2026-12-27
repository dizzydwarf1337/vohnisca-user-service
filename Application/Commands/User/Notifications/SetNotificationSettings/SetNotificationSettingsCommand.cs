using Application.Core.Mediatr.Requests;
using Application.Core.Notifications;

namespace Application.Commands.User.Notifications.SetNotificationSettings;

// What isn't given stays as it is.
public class SetNotificationSettingsCommand : UserRequest<NotificationSettingsView>
{
    public bool? MailEnabled { get; set; }

    public List<Kind>? Kinds { get; set; }

    public class Kind
    {
        public string Code { get; set; }

        public bool? Site { get; set; }

        public bool? Mail { get; set; }
    }
}
