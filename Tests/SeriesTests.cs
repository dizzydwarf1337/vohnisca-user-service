using Application.Core.Schedule;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;

namespace Tests;

// The dates a series writes and the calendar they are read from.
public class SeriesTests
{
    private const string Warsaw = "Europe/Warsaw";
    private static readonly SessionTerms Terms = new() { Title = "Паром", Minutes = 240 };

    private static DateTime Utc(int year, int month, int day, int hour, int minute = 0) => new(year, month, day, hour, minute, 0, DateTimeKind.Utc);

    private static SessionSeries Series(DateTime start, RepeatKind repeat = RepeatKind.Weekly, int every = 1, DayOfWeek[]? days = null, DateOnly? until = null, int? count = null)
        => SessionSeries.Of(Guid.NewGuid(), Guid.NewGuid(), Terms, start, Warsaw, repeat, every, days, until, count);

    [Fact]
    public void SevenInTheEvening_StaysSeven_WhenTheClocksChange()
    {
        // The clocks go forward on 28 March 2027.
        var starts = Series(Utc(2027, 3, 19, 18), count: 3).Write(Utc(2027, 3, 1, 0)).Select(s => s.StartsAt);
        Assert.Equal([Utc(2027, 3, 19, 18), Utc(2027, 3, 26, 18), Utc(2027, 4, 2, 17)], starts);
    }

    [Fact]
    public void TheHourTheClocksSkip_IsAnHourLater_AndOfTheRepeatedOne_TheFirst()
    {
        Assert.Equal(Utc(2027, 3, 28, 1, 30), LocalTime.ToUtc(new(2027, 3, 28), new(2, 30), Warsaw));
        Assert.Equal(Utc(2027, 10, 31, 0, 30), LocalTime.ToUtc(new(2027, 10, 31), new(2, 30), Warsaw));
    }

    [Fact]
    public void EveryOtherWeek_OnItsDays_FromTheFirstDateOn()
    {
        // A Friday; the Tuesday of its week has gone by.
        var dates = Series(Utc(2027, 1, 8, 18), every: 2, days: [DayOfWeek.Tuesday], count: 5).Write(Utc(2027, 1, 1, 0)).Select(s => s.StartsAt.Day);
        Assert.Equal([8, 19, 22, 2, 5], dates);
    }

    [Fact]
    public void Monthly_IsTheSameWeekdayOfTheMonth_AndAFifthOneTheLast()
    {
        Assert.Equal([9, 13, 13], Series(Utc(2027, 1, 9, 18), RepeatKind.Monthly, count: 3).Write(Utc(2027, 1, 1, 0)).Select(s => s.StartsAt.Day));
        Assert.Equal([29, 26, 26, 30], Series(Utc(2027, 1, 29, 18), RepeatKind.Monthly, count: 4).Write(Utc(2027, 2, 1, 0)).Select(s => s.StartsAt.Day));
    }

    [Fact]
    public void ItIsWrittenSomeWeeksAhead_AndGoesOnFromThere()
    {
        var series = Series(Utc(2027, 1, 8, 18));
        var now = Utc(2027, 1, 1, 0);
        var first = series.Write(now);
        Assert.InRange(first[^1].StartsAt, now.AddDays(SessionSeries.DaysAhead - 7), now.AddDays(SessionSeries.DaysAhead + 1));
        Assert.Empty(series.Write(now));
        var next = Assert.Single(series.Write(now.AddDays(7)));
        Assert.Equal(first[^1].StartsAt.AddDays(7).Date, next.StartsAt.Date);
        Assert.False(series.Over);
    }

    [Fact]
    public void Until_IsItsLastDay_AndThenItIsOver()
    {
        var series = Series(Utc(2027, 1, 8, 18), until: new(2027, 1, 22));
        Assert.Equal(3, series.Write(Utc(2027, 1, 1, 0)).Count);
        Assert.True(series.Over);
    }

    [Fact]
    public void Shifted_ItGoesOnOnItsNewDay()
    {
        var series = Series(Utc(2027, 1, 8, 18), days: [DayOfWeek.Sunday]);
        series.Write(Utc(2027, 1, 1, 0));
        // From Friday at seven to Saturday at eight.
        series.Shift(Utc(2027, 1, 15, 18), Utc(2027, 1, 16, 19), Terms, Warsaw);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Saturday], series.Weekdays.Order());
        var next = series.Write(Utc(2027, 1, 8, 0));
        Assert.All(next, s => Assert.Contains(s.StartsAt.DayOfWeek, new[] { DayOfWeek.Monday, DayOfWeek.Saturday }));
        Assert.All(next, s => Assert.Equal(20, LocalTime.Of(s.StartsAt, Warsaw).Hour));
    }

    [Fact]
    public void TheCalendar_IsEscaped_Folded_AndSaysWhatIsCancelled()
    {
        var session = PlannedSession.Of(Guid.NewGuid(), Guid.NewGuid(),
            new SessionTerms { Title = "Паром; ночь, туман", Notes = "Первая\nвторая " + new string('ы', 100), Place = "Стол", Minutes = 90 }, Utc(2027, 1, 8, 18), Warsaw, Utc(2027, 1, 1, 0));
        session.Cancel(null);
        var text = ICalendar.Of([session], _ => "Корона", "Vohnisca");
        var lines = text.Split("\r\n");
        Assert.All(lines, l => Assert.InRange(System.Text.Encoding.UTF8.GetByteCount(l), 0, 75));
        var whole = text.Replace("\r\n ", "");
        Assert.Contains(@"SUMMARY:Корона: Паром\; ночь\, туман", whole);
        Assert.Contains(@"DESCRIPTION:Первая\nвторая ыы", whole);
        Assert.Contains("DTSTART:20270108T180000Z\r\nDTEND:20270108T193000Z", whole);
        Assert.Contains("SEQUENCE:1", whole);
        Assert.Contains("STATUS:CANCELLED", whole);
    }
}
