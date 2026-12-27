using Application.Core.Mediatr.Requests;

namespace Application.Queries.Public.GetCalendar;

// The .ics a calendar application asks for again and again. It signs in nowhere: the key is all it has.
public class GetCalendarQuery : PublicRequest<string>
{
    public string Key { get; set; }
}
