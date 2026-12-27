using MassTransit;

namespace Application.Consumers.Sessions.TableLive;

// The session service's contract (Messaging/SessionEvents.cs there).
[EntityName("table-live")]
[MessageUrn("vohnisca:table-live")]
public record TableLiveEvent(Guid SessionId, string CampaignTitle, List<Guid> UserIds);
