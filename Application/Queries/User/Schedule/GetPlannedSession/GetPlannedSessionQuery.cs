using Application.Core.Mediatr.Requests;
using Application.Core.Schedule;

namespace Application.Queries.User.Schedule.GetPlannedSession;

public class GetPlannedSessionQuery : UserRequest<SessionView>
{
    public Guid Id { get; set; }
}
