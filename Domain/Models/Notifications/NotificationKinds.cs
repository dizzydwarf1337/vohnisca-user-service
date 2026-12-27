namespace Domain.Models.Notifications;

// The codes a sender may notify of (notification.requested). One that isn't here came from a newer sender: it is kept and mailed all
// the same, only nobody can switch it off by itself.
public static class NotificationKinds
{
    public static readonly IReadOnlyList<string> All =
    [
        "campaign.invited", "campaign.joined",
        "character.requested", "character.approved", "character.rejected",
        "request.waiting", "request.decided",
        "chapter.opened", "material.opened", "item.given",
        "quest.opened", "quest.done",
        "discussion.replied", "discussion.mentioned",
        "poll.opened", "poll.closed",
        "session.scheduled", "session.moved", "session.cancelled", "session.started",
        "experience.awarded",
    ];

    // Decision 135: only an invitation, the answer to a request and a game scheduled, moved or cancelled are worth a letter.
    private static readonly HashSet<string> Mailed =
        ["campaign.invited", "character.approved", "character.rejected", "request.decided", "session.scheduled", "session.moved",
            "session.cancelled"];

    // "5 new messages": the number says it all. Any other kind folds only what is the same to the last arg, or a decision would
    // be hidden behind the next one.
    private static readonly HashSet<string> Counted =
        ["discussion.replied", "request.waiting", "material.opened", "item.given"];

    public static bool CanBeMailed(string code) => Mailed.Contains(code) || !All.Contains(code);

    public static bool IsCounted(string code) => Counted.Contains(code);
}
