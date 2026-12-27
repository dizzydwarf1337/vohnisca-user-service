using Domain.Common;
using Domain.Models.Chats;
using Domain.Models.Notifications;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;

namespace Domain.Models.Users;

public class User
{
    protected User()
    {
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public DateTime? LastSeenAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public string UserName { get; private set; }

    public string Email { get; private set; }

    public string Bio { get; private set; }

    // Whoever has it reads the user's schedule: the address a calendar subscribes to.
    public string? CalendarKey { get; private set; }

    public string ProfilePicturePath { get; private set; } = string.Empty;

    public virtual ICollection<User> Friends { get; set; } = new List<User>();
    public virtual ICollection<Chat> Chats { get; set; } = new List<Chat>();
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<FriendRequest> SentFriendRequests { get; set; } = new List<FriendRequest>();

    public virtual ICollection<FriendRequest> ReceivedFriendRequests { get; set; } = new List<FriendRequest>();

    public UserSettings UserSettings { get; init; }

    public static Either<Error, User> Create(string userName, string email, string bio, Guid? userId = null)
    {
        if (string.IsNullOrWhiteSpace(userName)) return Error.New("Username is empty");
        if (string.IsNullOrWhiteSpace(email)) return Error.New("Email is empty");

        return new User
        {
            Id = userId ?? Guid.NewGuid(),
            UserName = userName.Trim(),
            Email = email.Trim(),
            Bio = bio.Trim(),
            UserSettings = new UserSettings
            {
                Status = UserStatus.RequiredActivate
            }
        };
    }

    public Either<Error, User> UpdateEmail(string newEmail)
    {
        if (Email.Equals(newEmail, StringComparison.OrdinalIgnoreCase))
            return Error.New("User already has this email");
        if (string.IsNullOrWhiteSpace(newEmail) || !newEmail.Contains('@'))
            return Error.New("Invalid email format");

        Email = newEmail.Trim();
        UpdatedAt = DateTime.UtcNow;
        return this;
    }

    public Either<Error, User> UpdateUserData(string newUserName, string newBio)
    {
        if (string.IsNullOrEmpty(newUserName))
            return Error.New("Invalid user name");

        UserName = newUserName.Trim();
        Bio = newBio?.Trim() ?? string.Empty;
        UpdatedAt = DateTime.UtcNow;

        return this;
    }

    public Either<Error, User> AddFriend(User user)
    {
        if (Friends.Contains(user))
            return Refusal.UsersAreFriends;

        Friends.Add(user);
        if (!user.Friends.Contains(this))
            user.Friends.Add(this);

        return this;
    }

    public Either<Error, User> RemoveFriend(User user)
    {
        if (!Friends.Contains(user))
            return Refusal.NotFriends;

        Friends.Remove(user);
        if (user.Friends.Contains(this))
            user.Friends.Remove(this);

        return this;
    }

    public Either<Error, User> Seen()
    {
        LastSeenAt = DateTime.UtcNow;
        return this;
    }

    public Either<Error, User> Activate()
    {
        if (UserSettings.Status == UserStatus.Activated)
            return Error.New("User already active");

        UserSettings.Status = UserStatus.Activated;
        UserSettings.ActivatedAt = DateTime.UtcNow;
        UserSettings.BlockedAt = null;
        UserSettings.DeletedAt = null;
        return this;
    }

    public Either<Error, User> Block()
    {
        if (UserSettings.Status == UserStatus.Blocked)
            return Error.New("User already blocked");
        UserSettings.Status = UserStatus.Blocked;
        UserSettings.BlockedAt = DateTime.UtcNow;
        UserSettings.ActivatedAt = null;
        UserSettings.DeletedAt = null;
        return this;
    }

    public Either<Error, User> Delete()
    {
        if (UserSettings.Status == UserStatus.Deleted)
            return Error.New("User already deleted");
        // Both are unique: a second deleted user would collide with the first on an empty one.
        UserName = $"deleted-{Id.ToString("N")[..12]}";
        Email = $"{Id:N}@deleted";
        Bio = "";
        ProfilePicturePath = "";
        CalendarKey = null;
        UserSettings.Status = UserStatus.Deleted;
        UserSettings.DeletedAt = DateTime.UtcNow;
        UserSettings.BlockedAt = null;
        UserSettings.ActivatedAt = null;
        return this;
    }

    public Either<Error, User> SetProfilePicture(string url)
    {
        if (ProfilePicturePath.Equals(url, StringComparison.OrdinalIgnoreCase))
            return this;

        ProfilePicturePath = url;

        return this;
    }

    // The former address stops working.
    public string RenewCalendarKey() => CalendarKey = Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));

    public User Configure(Action<UserSettings> change)
    {
        change(UserSettings);
        UpdatedAt = DateTime.UtcNow;
        return this;
    }

    public Either<Error, User> SetProfileVisibility(bool isPrivate)
    {
        if (UserSettings.IsPrivate != isPrivate)
        {
            UserSettings.IsPrivate = isPrivate;
        }

        return this;
    }
}