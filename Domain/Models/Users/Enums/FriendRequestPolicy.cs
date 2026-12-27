namespace Domain.Models.Users.Enums;

// Who may send the user a friend request.
public enum FriendRequestPolicy
{
    Everyone,
    FriendsOfFriends,
    Nobody
}
