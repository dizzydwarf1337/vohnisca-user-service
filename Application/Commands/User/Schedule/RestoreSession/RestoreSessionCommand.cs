using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.RestoreSession;

public class RestoreSessionCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
}
