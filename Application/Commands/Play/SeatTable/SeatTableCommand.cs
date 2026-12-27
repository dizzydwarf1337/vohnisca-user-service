using Application.Core.Mediatr.Requests;
using Unit = LanguageExt.Unit;

namespace Application.Commands.Play.SeatTable;

// Who sits at a live table now, all of them.
public class SeatTableCommand : PublicRequest<Unit>
{
    public Guid SessionId { get; set; }
    public string CampaignTitle { get; set; }
    public IReadOnlyCollection<Guid> UserIds { get; set; }
}
