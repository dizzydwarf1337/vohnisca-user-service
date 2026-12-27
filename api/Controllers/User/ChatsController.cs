using Application.Commands.User.Chats.DeleteMessage;
using Application.Commands.User.Chats.OpenChat;
using Application.Commands.User.Chats.ReadChat;
using Application.Commands.User.Chats.SendMessage;
using Application.Queries.User.Chats.GetChats;
using Application.Queries.User.Chats.GetMessages;
using MediatR;

namespace api.Controllers.User;

public class ChatsController(IMediator mediator) : BaseController(mediator)
{
    public async Task<object> GetChats()
        => await HandleRpcResponse(new GetChatsQuery());

    public async Task<object> OpenChat(OpenChatCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> GetMessages(GetMessagesQuery request)
        => await HandleRpcResponse(request);

    public async Task<object> SendMessage(SendMessageCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> ReadChat(ReadChatCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> DeleteMessage(DeleteMessageCommand request)
        => await HandleRpcResponse(request);
}
