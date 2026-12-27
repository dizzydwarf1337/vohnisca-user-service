namespace Application.Queries.User.Chats;

// Content is null once deleted. IsRead: the other one has seen it.
public record ChatMessage(Guid Id, Guid ChatId, Guid SenderId, string? Content, DateTime SentAt, bool IsDeleted, bool IsRead);
