using Application.Interfaces.Data;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Core.Users;

// The votes for a person in one role. CanVote: the viewer has played with them so, and may rate them.
public record UserRating(int Up, int Down, int Score, int MyVote, bool CanVote);

// Null: a closed profile shows no rating to one who may not vote for it.
public record UserRatings(UserRating? Gm, UserRating? Player)
{
    public UserRating? In(PlayRole role) => role == PlayRole.Gm ? Gm : Player;
}

public static class Ratings
{
    // A GM is rated by the players of a session they ran, a player by the GM of a session they played in.
    public static async Task<IReadOnlyCollection<PlayRole>> MayRate(this IUserData data, Guid viewer, Guid target, CancellationToken ct)
        => (await data.PlayedSessions
                .Where(p => p.UserId == target && data.PlayedSessions.Any(v => v.UserId == viewer && v.SessionId == p.SessionId && v.AsGm != p.AsGm))
                .Select(p => p.AsGm).Distinct().ToListAsync(ct))
            .Select(asGm => asGm ? PlayRole.Gm : PlayRole.Player).ToArray();

    public static async Task<UserRatings> RatingsOf(this IUserData data, Guid target, Guid viewer, CancellationToken ct)
    {
        var votes = await data.UserVotes.Where(v => v.TargetId == target).GroupBy(v => v.Role).Select(g => new
        {
            Role = g.Key,
            Up = g.Count(v => v.Value > 0),
            Down = g.Count(v => v.Value < 0),
            Mine = g.Sum(v => v.VoterId == viewer ? v.Value : 0),
        }).ToListAsync(ct);
        var may = await data.MayRate(viewer, target, ct);

        UserRating In(PlayRole role)
        {
            var given = votes.FirstOrDefault(v => v.Role == role);
            var (up, down) = (given?.Up ?? 0, given?.Down ?? 0);
            return new UserRating(up, down, up - down, given?.Mine ?? 0, may.Contains(role));
        }

        return new UserRatings(In(PlayRole.Gm), In(PlayRole.Player));
    }
}
