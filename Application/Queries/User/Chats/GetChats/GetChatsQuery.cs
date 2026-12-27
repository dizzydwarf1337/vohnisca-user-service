using Application.Core.Mediatr.Requests;

namespace Application.Queries.User.Chats.GetChats;

// The chats something was said in, the latest first.
public class GetChatsQuery : UserRequest<ChatView[]>;
