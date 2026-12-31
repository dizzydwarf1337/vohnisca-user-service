using Domain.Models.Schedule.Enums;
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

    public static readonly Error WrongVote = DomainError.Of("community.wrong-vote", "A vote is 1, -1 or 0", 422);
    public static readonly Error OwnNotRated = DomainError.Of("community.own-not-rated", "You cannot rate yourself", 409);
    public static readonly Error NotPlayedTogether = DomainError.Of("community.not-played-together", "Only those who have played a session together rate each other", 403);

    public static readonly Error ChatNotFound = DomainError.Of("chat.not-found", "Chat not found", 404);
    public static readonly Error MessageNotFound = DomainError.Of("chat.message-not-found", "Message not found", 404);
    public static readonly Error MessagesToFriendsOnly = DomainError.Of("chat.friends-only", "You can only message your friends", 403);

    public static readonly Error NotificationNotFound = DomainError.Of("notification.not-found", "Notification not found", 404);
    public static readonly Error UnsubscribeKeyInvalid = DomainError.Of("notification.unsubscribe-key-invalid", "The unsubscribe link is not valid", 404);

    public static readonly Error CampaignNotFound = DomainError.Of("campaign.not-found", "Campaign not found", 404);
    public static readonly Error SessionNotFound = DomainError.Of("schedule.session-not-found", "The planned session is not found", 404);
    public static readonly Error PollNotFound = DomainError.Of("schedule.poll-not-found", "The poll is not found", 404);
    public static readonly Error BusyTimeNotFound = DomainError.Of("schedule.busy-time-not-found", "The busy time is not found", 404);
    // As the campaign service refuses: the client names the right by its key.
    public static Error Denied(ScheduleRights right)
    {
        MessageArg needed = new[] { (MessageArg)new Term($"right.key.{right.Key()}", right.Key()) };
        return DomainError.Of("permission.denied", $"You may not do this in the campaign: {needed:anyOf} is needed", 403);
    }

    public static readonly Error StartsInPast = DomainError.Of("schedule.in-past", "Choose a time that is still to come", NoStatus).At("startsAt");
    public static readonly Error TimesInPast = DomainError.Of("schedule.in-past", "Choose times that are still to come", NoStatus).At("times");
    public static readonly Error ClosesTooLate = DomainError.Of("schedule.poll-closes-wrong", "The votes must end between now and the last of the times", NoStatus).At("closesAt");
    public static readonly Error SessionOver = DomainError.Of("schedule.session-over", "The session has already begun", 409);
    public static readonly Error SessionCancelled = DomainError.Of("schedule.session-cancelled", "The session is cancelled", 409);
    public static readonly Error PollClosed = DomainError.Of("schedule.poll-closed", "The poll is closed", 409);
    public static readonly Error EveryoneAnswered = DomainError.Of("schedule.everyone-answered", "Everyone has answered already", 409);
    public static readonly Error NudgedRecently = DomainError.Of("schedule.nudged-recently", "They were reminded not long ago", 409);
    public static readonly Error TooManyPolls = DomainError.Of("schedule.too-many-polls", "The campaign has too many open polls", 409);
    public static readonly Error TooMuchBusyTime = DomainError.Of("schedule.too-much-busy-time", "Remove some of the busy times first", 409);
    public static readonly Error CalendarNotFound = DomainError.Of("schedule.calendar-not-found", "The calendar is not found", 404);

    public static Error RequestNotFound(string text) => DomainError.Of(new Message("friend-request.not-found", text), 404);

    // Accepted, rejected, withdrawn or deleted: nothing is left to decide.
    public static Error RequestDecided(string text) => DomainError.Of(new Message("friend-request.already-decided", text), NoStatus);
}
