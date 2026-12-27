using Domain.Models.Schedule.Enums;

namespace Domain.Models.Schedule;

// A game that repeats. Its dates are sessions of their own, written some weeks ahead, so each is answered, moved and
// cancelled by itself; the series only knows how to go on.
public class SessionSeries
{
    public const int DaysAhead = 90;

    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CampaignId { get; init; }
    public Party Party { get; init; } = null!;
    public Guid PlannedBy { get; init; }

    public RepeatKind Repeat { get; init; }
    // Every so many weeks or months.
    public int Every { get; init; }
    // A bit for each weekday, Sunday's the first.
    public int Days { get; private set; }

    // In the time zone's own time: seven in the evening stays seven when the clocks change.
    public DateOnly From { get; private set; }
    public TimeOnly Time { get; private set; }
    public string TimeZone { get; private set; } = "UTC";
    public DateOnly? Until { get; private set; }
    public int? Count { get; init; }

    public DateOnly? Last { get; private set; }
    public int Made { get; private set; }
    public bool Stopped { get; set; }

    public SessionTerms Terms { get; private set; } = new();

    public IEnumerable<DayOfWeek> Weekdays => Enum.GetValues<DayOfWeek>().Where(d => (Days & Bit(d)) != 0);
    public bool Over => Stopped || Made >= Count || Next() is not { } next || next > Until;

    public static SessionSeries Of(Guid campaignId, Guid plannedBy, SessionTerms terms, DateTime startsAt, string timeZone,
        RepeatKind repeat, int every, IEnumerable<DayOfWeek>? days, DateOnly? until, int? count)
    {
        var local = LocalTime.Of(startsAt, timeZone);
        var from = DateOnly.FromDateTime(local);
        return new SessionSeries
        {
            CampaignId = campaignId, PlannedBy = plannedBy, Terms = terms, TimeZone = timeZone, Repeat = repeat, Every = every, Until = until, Count = count,
            From = from, Time = TimeOnly.FromDateTime(local),
            Days = (days ?? []).Aggregate(Bit(from.DayOfWeek), (bits, day) => bits | Bit(day)),
        };
    }

    // The sessions not written yet, up to DaysAhead from now; the first one whatever its date.
    public List<PlannedSession> Write(DateTime now)
    {
        var made = new List<PlannedSession>();
        if (Stopped) return made;
        var horizon = DateOnly.FromDateTime(now).AddDays(DaysAhead);
        foreach (var date in Dates())
        {
            if (Made >= Count || date > Until || (date > horizon && Made > 0)) break;
            var starts = LocalTime.ToUtc(date, Time, TimeZone);
            (Last, Made) = (date, Made + 1);
            // The service was away for so long that the date went by.
            if (starts > now || Made == 1)
                made.Add(PlannedSession.Of(CampaignId, PlannedBy, Terms, starts, TimeZone, now, Id));
        }
        return made;
    }

    // This date and the ones after it are others now, and those to come follow them.
    public void Shift(DateTime was, DateTime startsAt, SessionTerms terms, string timeZone)
    {
        var (before, after) = (LocalTime.Of(was, TimeZone), LocalTime.Of(startsAt, timeZone));
        var days = DateOnly.FromDateTime(after).DayNumber - DateOnly.FromDateTime(before).DayNumber;
        (Terms, TimeZone, Time, From) = (terms, timeZone, TimeOnly.FromDateTime(after), DateOnly.FromDateTime(after));
        if (days == 0) return;
        Days = Weekdays.Aggregate(0, (bits, day) => bits | Bit((DayOfWeek)((((int)day + days) % 7 + 7) % 7)));
        Until = Until?.AddDays(days);
        Last = Last?.AddDays(days);
    }

    private DateOnly? Next() => Dates().Cast<DateOnly?>().FirstOrDefault();

    // After Last, without an end.
    private IEnumerable<DateOnly> Dates()
    {
        if (Repeat == RepeatKind.Monthly)
        {
            var first = new DateOnly(From.Year, From.Month, 1);
            var last = Last is { } l ? l.Year * 12 + l.Month : 0;
            for (var month = 0; month < 12 * 100; month += Every)
            {
                var at = first.AddMonths(month);
                if (at.Year * 12 + at.Month > last) yield return SameWeekday(at);
            }
            yield break;
        }
        var monday = From.AddDays(-Of(From.DayOfWeek));
        for (var week = 0; week < 52 * 100; week += Every)
            foreach (var day in Weekdays.OrderBy(Of))
            {
                var date = monday.AddDays(week * 7 + Of(day));
                if (date >= From && (Last is null || date > Last)) yield return date;
            }

        // From Monday on.
        static int Of(DayOfWeek day) => ((int)day + 6) % 7;
    }

    // A fifth one is the last: a month may have four.
    private DateOnly SameWeekday(DateOnly month)
    {
        var nth = (From.Day - 1) / 7;
        var first = month.AddDays(((int)From.DayOfWeek - (int)month.DayOfWeek + 7) % 7);
        var date = first.AddDays(7 * nth);
        return date.Month == month.Month ? date : date.AddDays(-7);
    }

    private static int Bit(DayOfWeek day) => 1 << (int)day;
}
