namespace Domain.Models.Schedule.Enums;

// What a member may do with the campaign's schedule; any of them together. The game master has them all, a co-master those
// the campaign's creator gave.
[Flags]
public enum ScheduleRights
{
    None = 0,
    Plan = 1,
    // And bring a cancelled one back.
    Cancel = 2,
    // Choose the time of a poll and withdraw someone else's.
    Polls = 4,
    Remind = 8,
    All = Plan | Cancel | Polls | Remind
}

public static class ScheduleRightsExtensions
{
    // As the campaign service calls them.
    private static readonly (ScheduleRights Right, string Key)[] Known =
    [
        (ScheduleRights.Plan, "schedule.plan"), (ScheduleRights.Cancel, "schedule.cancel"),
        (ScheduleRights.Polls, "schedule.polls"), (ScheduleRights.Remind, "schedule.remind"),
    ];

    public static string Key(this ScheduleRights right) => Known.First(k => k.Right == right).Key;

    public static ScheduleRights Of(IEnumerable<string> keys)
        => keys.Aggregate(ScheduleRights.None, (all, key) => all | Known.FirstOrDefault(k => k.Key == key).Right);
}
