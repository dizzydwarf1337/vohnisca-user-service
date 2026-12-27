using Domain.Models.Users;

namespace Application.Core.Users;

// Here means seen by the hub's own beat a moment ago (UserPresence), so it holds for any number of instances and ends
// by itself when one falls.
public static class Presence
{
    public static readonly TimeSpan Beat = TimeSpan.FromSeconds(45);
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(2);

    public static DateTime OnlineSince => DateTime.UtcNow - Window;

    public static bool IsOnline(User user) => !user.UserSettings.HideOnline && user.LastSeenAt > OnlineSince;

    public static DateTime? LastSeen(User user) => user.UserSettings.HideOnline ? null : user.LastSeenAt;
}
