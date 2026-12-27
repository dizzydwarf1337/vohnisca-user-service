using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.DropPoll;

public class DropPollCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
}
