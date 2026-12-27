using MassTransit;

namespace Application.Consumers.Users.UserDeleted;

// The auth service's contract.
[EntityName("user-deleted")]
[MessageUrn("vohnisca:user-deleted")]
public record UserDeletedEvent(Guid UserId);
