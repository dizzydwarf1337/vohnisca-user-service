using MassTransit;

namespace Application.Events;

// Asks the session service to tell of every session played so far (SessionPlayedEvent for each).
[EntityName("session-results-requested")]
[MessageUrn("vohnisca:session-results-requested")]
public record SessionResultsRequestedEvent(DateTime RequestedAt);
