using Application.Core.Mediatr.Requests;
using Domain.Models.Users.Enums;

namespace Application.Queries.User.Settings.GetSettings;

public class GetSettingsQuery : UserRequest<GetSettingsQuery.Result>
{
    public record Result(
        bool IsPrivate,
        bool HideOnline,
        bool HideCampaigns,
        bool HideStats,
        FriendRequestPolicy FriendRequests,
        bool NotifyFriendRequests,
        bool NotifyFriendAccepted,
        string? Locale,
        string? TimeZone,
        bool NotifySessions,
        bool MailSessions,
        bool MailReminders,
        int[] ReminderLeads);
}
