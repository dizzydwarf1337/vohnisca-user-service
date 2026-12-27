namespace Domain.Models.Notifications.Enums;

// What happened: the client has a phrase for each. System is shown by its own title and content.
public enum NotificationKind
{
    System,
    Welcome,
    FriendRequest,
    FriendAccepted,
    SessionPlanned,
    SessionMoved,
    SessionChanged,
    SessionCancelled,
    SessionRestored,
    SessionReminder,
    SessionUnanswered,
    SessionAnswered,
    SessionTally,
    PollStarted,
    PollSettled,
    PollEnded,
    PollDropped,
    // News of a campaign (notification.requested): its phrase is chosen by Code, not by this.
    Campaign
}
