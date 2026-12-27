using Application.Interfaces.Data;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Core.Users;

// Who is what to whom, in one place for every query and command that asks.
public static class Relations
{
    public static Task<bool> AreFriends(this IUserData data, Guid first, Guid second, CancellationToken ct)
        => data.Users.AnyAsync(u => u.Id == first && u.Friends.Any(f => f.Id == second), ct);

    // Either has blocked the other.
    public static Task<bool> IsBlocked(this IUserData data, Guid first, Guid second, CancellationToken ct)
        => data.UserBlocks.AnyAsync(b => b.BlockerId == first && b.BlockedId == second || b.BlockerId == second && b.BlockedId == first, ct);

    public static async Task<Dictionary<Guid, UserRelation>> RelationsOf(this IUserData data, Guid viewer, IReadOnlyCollection<Guid> others, CancellationToken ct)
    {
        var relations = others.Distinct().ToDictionary(id => id, id => id == viewer ? UserRelation.Self : UserRelation.None);

        var requests = await data.FriendRequests
            .Where(r => r.Status == FriendRequestStatus.Pending
                && (r.SentBy == viewer && others.Contains(r.SentTo) || r.SentTo == viewer && others.Contains(r.SentBy)))
            .Select(r => new { r.SentBy, r.SentTo })
            .ToListAsync(ct);
        foreach (var request in requests)
            if (request.SentBy == viewer) relations[request.SentTo] = UserRelation.RequestSent;
            else relations[request.SentBy] = UserRelation.RequestReceived;

        var friends = await data.Users.Where(u => u.Id == viewer).SelectMany(u => u.Friends)
            .Where(f => others.Contains(f.Id)).Select(f => f.Id).ToListAsync(ct);
        foreach (var id in friends) relations[id] = UserRelation.Friend;

        var blocked = await data.UserBlocks.Where(b => b.BlockerId == viewer && others.Contains(b.BlockedId))
            .Select(b => b.BlockedId).ToListAsync(ct);
        foreach (var id in blocked) relations[id] = UserRelation.Blocked;

        return relations;
    }
}
