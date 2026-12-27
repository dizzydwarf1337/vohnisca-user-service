using System.Globalization;
using System.Text;
using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;

namespace Application.Core.Schedule;

// iCalendar (RFC 5545): what Google, Apple and Outlook calendars read. The same session has the same UID in every copy,
// and SEQUENCE says which is the newer one.
public static class ICalendar
{
    public const string MediaType = "text/calendar";

    public static string Of(IEnumerable<PlannedSession> sessions, Func<PlannedSession, string> campaign, string? name = null)
    {
        var text = new StringBuilder();
        void Line(string line) => Fold(text, line);

        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//Vohnisca//Schedule//EN");
        Line("CALSCALE:GREGORIAN");
        Line("METHOD:PUBLISH");
        if (name is not null)
        {
            Line($"X-WR-CALNAME:{Escape(name)}");
            Line("REFRESH-INTERVAL;VALUE=DURATION:PT1H");
            Line("X-PUBLISHED-TTL:PT1H");
        }
        foreach (var session in sessions)
        {
            Line("BEGIN:VEVENT");
            Line($"UID:{session.Id}@vohnisca");
            Line($"SEQUENCE:{session.Revision}");
            Line($"DTSTAMP:{Time(session.CreatedAt)}");
            Line($"DTSTART:{Time(session.StartsAt)}");
            Line($"DTEND:{Time(session.EndsAt)}");
            Line($"SUMMARY:{Escape(Summary(campaign(session), session.Terms.Title))}");
            if (session.Terms.Notes.Length > 0) Line($"DESCRIPTION:{Escape(session.Terms.Notes)}");
            if (session.Terms.Place.Length > 0) Line($"LOCATION:{Escape(session.Terms.Place)}");
            Line(session.State == SessionState.Cancelled ? "STATUS:CANCELLED" : "STATUS:CONFIRMED");
            Line("END:VEVENT");
        }
        Line("END:VCALENDAR");
        return text.ToString();
    }

    private static string Summary(string campaign, string title) => title.Length == 0 ? campaign : campaign.Length == 0 ? title : $"{campaign}: {title}";

    private static string Time(DateTime at) => at.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture);

    private static string Escape(string text)
        => text.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");

    // A line is 75 bytes at most; what is left goes on after a space. A character is never cut in two.
    private static void Fold(StringBuilder text, string line)
    {
        var bytes = 0;
        foreach (var rune in line.EnumerateRunes())
        {
            if (bytes + rune.Utf8SequenceLength > 74)
            {
                text.Append("\r\n ");
                bytes = 1;
            }
            text.Append(rune.ToString());
            bytes += rune.Utf8SequenceLength;
        }
        text.Append("\r\n");
    }
}
