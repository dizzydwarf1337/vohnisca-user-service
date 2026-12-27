using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.DeleteBusyTime;

public class DeleteBusyTimeCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
}
