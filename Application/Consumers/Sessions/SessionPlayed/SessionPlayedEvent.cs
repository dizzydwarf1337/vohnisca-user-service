using MassTransit;

namespace Application.Consumers.Sessions.SessionPlayed;

// The session service's contract (Messaging/SessionEvents.cs there).
[EntityName("session-played")]
[MessageUrn("vohnisca:session-played")]
public record SessionPlayedEvent(
    Guid SessionId,
    Guid CampaignId,
    string CampaignTitle,
    DateTime StartedAt,
    DateTime EndedAt,
    int Fights,
    List<SessionPlayedEvent.Seat> Seats)
{
    public record Seat(Guid UserId, bool Gm, Guid? CharacterId, int Dice, int Twenties, int Ones);
}
