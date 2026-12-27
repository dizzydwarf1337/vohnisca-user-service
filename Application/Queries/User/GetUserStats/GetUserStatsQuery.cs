using Application.Core.Mediatr.Requests;

namespace Application.Queries.User.GetUserStats;

public class GetUserStatsQuery : UserRequest<GetUserStatsQuery.Stats>
{
    public Guid Id { get; set; }

    // Months: the last twelve, the oldest first, the empty ones among them. Campaigns: null when the user hides them.
    public record Stats(
        int Sessions,
        int SessionsAsGm,
        int SessionsAsPlayer,
        int Minutes,
        int CampaignsPlayed,
        int CharactersPlayed,
        int DiceRolled,
        int Twenties,
        int Ones,
        int Fights,
        int Friends,
        DateTime? FirstPlayedAt,
        DateTime? LastPlayedAt,
        Month[] Months,
        Campaign[]? Campaigns);

    public record Month(int Year, int Number, int Sessions, int Minutes);

    public record Campaign(Guid Id, string Title, int Sessions, int Minutes, DateTime LastPlayedAt);
}
