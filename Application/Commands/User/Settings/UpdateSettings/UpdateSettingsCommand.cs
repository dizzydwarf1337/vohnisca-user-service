using Application.Core.Mediatr.Requests;
using Domain.Models.Users.Enums;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Settings.UpdateSettings;

// What isn't sent stays as it is: the page saves one switch at a time.
public class UpdateSettingsCommand : UserRequest<Unit>
{
    public bool? IsPrivate { get; set; }
    public bool? HideOnline { get; set; }
    public bool? HideCampaigns { get; set; }
    public bool? HideStats { get; set; }
    public FriendRequestPolicy? FriendRequests { get; set; }
    public bool? NotifyFriendRequests { get; set; }
    public bool? NotifyFriendAccepted { get; set; }
    // The site's language and the browser's clock.
    public string? Locale { get; set; }
    public string? TimeZone { get; set; }
    public bool? NotifySessions { get; set; }
    public bool? MailSessions { get; set; }
    public bool? MailReminders { get; set; }
    // Minutes before a session, of those ReminderLeads knows; an empty list is no reminders.
    public int[]? ReminderLeads { get; set; }
}
