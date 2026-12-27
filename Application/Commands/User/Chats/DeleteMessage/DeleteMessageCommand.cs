using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Chats.DeleteMessage;

public class DeleteMessageCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
}
