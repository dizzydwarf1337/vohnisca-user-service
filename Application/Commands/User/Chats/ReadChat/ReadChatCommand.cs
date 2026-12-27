using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Chats.ReadChat;

public class ReadChatCommand : UserRequest<Unit>
{
    public Guid ChatId { get; set; }
}
