using MassTransit;

namespace Application.Consumers.Users.UserEmailChanged;

// The auth service's contract.
[EntityName("user-email-changed")]
[MessageUrn("vohnisca:user-email-changed")]
public record UserEmailChangedEvent(Guid UserId, string UserMail);
