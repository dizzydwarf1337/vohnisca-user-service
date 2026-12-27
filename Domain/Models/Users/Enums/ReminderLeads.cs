namespace Domain.Models.Users.Enums;

// How long before a session its player is reminded; any of them together.
[Flags]
public enum ReminderLeads
{
    None = 0,
    HalfHour = 1,
    Hour = 2,
    ThreeHours = 4,
    Day = 8,
    TwoDays = 16,
    Week = 32
}

public static class ReminderLeadsExtensions
{
    private static readonly (ReminderLeads Lead, int Minutes)[] Known =
    [
        (ReminderLeads.HalfHour, 30), (ReminderLeads.Hour, 60), (ReminderLeads.ThreeHours, 180),
        (ReminderLeads.Day, 1440), (ReminderLeads.TwoDays, 2880), (ReminderLeads.Week, 10080),
    ];

    public static readonly int[] AllMinutes = Known.Select(k => k.Minutes).ToArray();

    public static int[] Minutes(this ReminderLeads leads) => Known.Where(k => leads.HasFlag(k.Lead)).Select(k => k.Minutes).ToArray();

    public static ReminderLeads Of(IEnumerable<int> minutes)
        => minutes.Aggregate(ReminderLeads.None, (all, m) => all | Known.FirstOrDefault(k => k.Minutes == m).Lead);
}
