using Domain.Models.Users.Enums;

namespace Domain.Models.Users;

public class UserSettings
{
    public DateTime? ActivatedAt { get; set; }

    public DateTime? BlockedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public UserStatus Status { get; set; }

    // Only friends see the profile.
    public bool IsPrivate { get; set; }

    // Nobody sees when the user is here, nor at which table.
    public bool HideOnline { get; set; }

    // The names of the campaigns the user plays in stay out of the profile and the friends' list.
    public bool HideCampaigns { get; set; }

    public bool HideStats { get; set; }

    public FriendRequestPolicy FriendRequests { get; set; } = FriendRequestPolicy.Everyone;

    public bool NotifyFriendRequests { get; set; } = true;

    public bool NotifyFriendAccepted { get; set; } = true;
}
