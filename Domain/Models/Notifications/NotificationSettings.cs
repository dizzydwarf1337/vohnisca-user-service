namespace Domain.Models.Notifications;

// Apart from the user: a save of the profile writes the user's whole row and would undo a change made meanwhile.
public class NotificationSettings
{
    private NotificationSettings() { }

    public NotificationSettings(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }

    public bool MailEnabled { get; set; } = true;

    // What is switched off, so a kind added later is on.
    public List<string> SiteOff { get; private set; } = [];

    public List<string> MailOff { get; private set; } = [];

    // The language of the site at the last visit. Null: none yet, the letter is in English.
    public string? Language { get; set; }

    // What a link in a letter knows its person by (UnsubscribeKeys).
    public Guid MailKey { get; private set; } = Guid.NewGuid();

    public DateTime? LastMailAt { get; set; }

    public bool OnSite(string code) => !SiteOff.Contains(code);

    public bool ByMail(string code) => NotificationKinds.CanBeMailed(code) && !MailOff.Contains(code);

    public void Switch(string code, bool? site, bool? mail)
    {
        // New lists: the change tracker compares the old one with the new.
        if (site is { } shown) SiteOff = Without(SiteOff, code, shown);
        if (mail is { } mailed && NotificationKinds.CanBeMailed(code)) MailOff = Without(MailOff, code, mailed);
    }

    private static List<string> Without(List<string> off, string code, bool on)
        => on ? off.Where(c => c != code).ToList() : off.Append(code).Distinct().ToList();
}
