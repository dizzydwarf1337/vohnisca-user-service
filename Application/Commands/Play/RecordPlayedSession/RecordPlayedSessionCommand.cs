using Application.Core.Mediatr.Requests;
using Domain.Models.Play;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Play.RecordPlayedSession;

// One session as each who sat at it played it.
public class RecordPlayedSessionCommand : PublicRequest<Unit>
{
    public Guid SessionId { get; set; }
    public IReadOnlyList<PlayedSession> Seats { get; set; }
}
