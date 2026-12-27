using Application.Core.Mediatr.Requests;
using Application.Queries.User.Chats;

namespace Application.Commands.User.Chats.OpenChat;

// The chat with this user, made if there is none yet.
public class OpenChatCommand : UserRequest<ChatView>
{
    public Guid UserId { get; set; }
}
