using Application.Core.Mediatr.Requests;
using Application.Queries.User.Chats;

namespace Application.Commands.User.Chats.SendMessage;

public class SendMessageCommand : UserRequest<ChatMessage>
{
    // The sender's own: the same message sent again (the answer got lost) is said once.
    public Guid Id { get; set; }
    public Guid ChatId { get; set; }
    public string Content { get; set; }
}
