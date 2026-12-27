using Application.Core.Mediatr.Requests;

namespace Application.Queries.User.Schedule.GetCalendarKey;

// Empty while the user hasn't asked for one.
public class GetCalendarKeyQuery : UserRequest<string>;
