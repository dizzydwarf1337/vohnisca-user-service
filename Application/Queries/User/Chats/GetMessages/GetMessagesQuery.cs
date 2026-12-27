using Application.Core.Mediatr.Requests;

namespace Application.Queries.User.Chats.GetMessages;

public class GetMessagesQuery : UserRequest<GetMessagesQuery.Page>
{
    public Guid ChatId { get; set; }

    // The oldest message had already: the ones before it come. None: the latest.
    public Guid? Before { get; set; }

    public int Take { get; set; } = 50;

    // In the order they were said.
    public record Page(ChatMessage[] Messages, bool HasMore);
}
