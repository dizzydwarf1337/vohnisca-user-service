using LanguageExt.Common;

namespace Domain.Common;

// What a person can be refused for here. Several texts of one meaning are one code; a record that isn't there and one
// the asker may not see are the same refusal.
// Typed Error, not DomainError: the left side of an Either is inferred from it.
public static class Refusal
{
    // What an Error of a text alone answers with, and these always have: the gateway tells its status by it.
    private const int NoStatus = 0;

    public static Error Unauthorized(string text) => DomainError.Of(new Message("common.unauthorized", text), 401);

    public static readonly Error UserNotFound = DomainError.Of("user.not-found", "User not found", 404);
    public static readonly Error MeNotFound = DomainError.Of("user.not-found", "User nor found", 404);
    public static readonly Error UserUnavailable = DomainError.Of("user.unavailable", "User does not exist or has been blocked", NoStatus);
    public static readonly Error UserPrivate = DomainError.Of("user.private", "User account is private", NoStatus);
    public static readonly Error NameTaken = DomainError.Of("user.name-taken", "Username already taken", NoStatus).At("userData.userName");

    public static readonly Error Forbidden = DomainError.Of("common.forbidden", "Only administrators are allowed to perform this action.", 403);
    public static readonly Error StatsHidden = DomainError.Of("user.stats-hidden", "The user hides their statistics", 403);
    public static readonly Error BlockYourself = DomainError.Of("user.block-yourself", "You cannot block yourself", NoStatus);
    public static readonly Error LibraryPortrait = DomainError.Of("image.unavailable", "Invalid library portrait.", NoStatus).At("userData.libraryImageUrl");
    public static readonly Error NotOptimized = DomainError.Of("image.not-optimized", "Expected a single optimized WebP avatar from the gateway.", NoStatus).At("userData.profilePicture");

    public static readonly Error FriendNotFound = DomainError.Of("friend.not-found", "Friend not found", NoStatus);
    public static readonly Error NotFriends = DomainError.Of("friend.not-friends", "Users are not friends", NoStatus);
    public static readonly Error YouAreFriends = DomainError.Of("friend.already-friends", "You are already friends", NoStatus);
    public static readonly Error UsersAreFriends = DomainError.Of("friend.already-friends", "Users already friends", NoStatus);
    public static readonly Error FriendNotAdded = DomainError.Of("common.unexpected", "Error while adding new friend", NoStatus);

    public static readonly Error RequestToYourself = DomainError.Of("friend-request.to-yourself", "You cannot send friend request to yourself", NoStatus);
    public static readonly Error RequestExists = DomainError.Of("friend-request.already-exists", "Pending friend request already exists", NoStatus);
    public static readonly Error RequestStillPending = DomainError.Of("friend-request.still-pending", "You cannot delete pending request.", NoStatus);

    // Not told apart from a block: the one blocked isn't told of it.
    public static readonly Error RequestsClosed = DomainError.Of("friend-request.closed", "This user does not take friend requests", 403);

    public static readonly Error ChatNotFound = DomainError.Of("chat.not-found", "Chat not found", 404);
    public static readonly Error MessageNotFound = DomainError.Of("chat.message-not-found", "Message not found", 404);
    public static readonly Error MessagesToFriendsOnly = DomainError.Of("chat.friends-only", "You can only message your friends", 403);

    public static readonly Error NotificationNotFound = DomainError.Of("notification.not-found", "Notification not found", 404);

    public static Error RequestNotFound(string text) => DomainError.Of(new Message("friend-request.not-found", text), 404);

    // Accepted, rejected, withdrawn or deleted: nothing is left to decide.
    public static Error RequestDecided(string text) => DomainError.Of(new Message("friend-request.already-decided", text), NoStatus);
}
