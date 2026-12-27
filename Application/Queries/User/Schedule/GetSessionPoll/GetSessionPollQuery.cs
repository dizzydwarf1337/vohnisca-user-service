using Application.Core.Mediatr.Requests;
using Application.Core.Schedule;

namespace Application.Queries.User.Schedule.GetSessionPoll;

public class GetSessionPollQuery : UserRequest<PollView>
{
    public Guid Id { get; set; }
}
