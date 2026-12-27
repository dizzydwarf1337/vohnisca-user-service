using Domain.Models.Notifications;

namespace Application.Core.Notifications;

public record NotificationSettingsView(bool MailEnabled, IReadOnlyList<NotificationSettingsView.Kind> Kinds)
{
    // Mail null: this kind is never mailed.
    public record Kind(string Code, bool Site, bool? Mail);

    public static NotificationSettingsView Of(NotificationSettings settings) => new(
        settings.MailEnabled,
        NotificationKinds.All
            .Select(code => new Kind(code, settings.OnSite(code), NotificationKinds.CanBeMailed(code) ? settings.ByMail(code) : null))
            .ToList());
}
