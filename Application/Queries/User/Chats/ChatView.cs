using Application.Core.Users;
using Application.Interfaces.Data;
using Domain.Models.Chats;
using Domain.Models.Users.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Queries.User.Chats;

// A chat as one of its two sees it. CanWrite: they are friends still.
public record ChatView(Guid Id, ChatView.Person With, ChatMessage? LastMessage, int Unread, bool CanWrite)
{
    public record Person(Guid Id, string UserName, string ProfilePicturePath, bool IsOnline, DateTime? LastSeen);

    public static IQueryable<Chat> Of(IUserData data, Guid userId)
        => data.Chats.Where(c => !c.IsGroupChat && !c.IsDeleted && c.Participants.Any(p => p.Id == userId));

    public static async Task<ChatView[]> Read(IUserData data, IQueryable<Chat> chats, Guid userId, CancellationToken ct)
    {
        var rows = await chats.AsNoTracking().Select(c => new
        {
            c.Id,
            Other = c.Participants.First(p => p.Id != userId),
            Last = c.Messages.OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id)
                .Select(m => new ChatMessage(m.Id, m.ChatId, m.SenderId, m.Content, m.SentAt, m.IsDeleted, m.ReadStatuses.Any(r => r.UserId != m.SenderId)))
                .FirstOrDefault(),
            Unread = c.Messages.Count(m => m.SenderId != userId && !m.IsDeleted && m.ReadStatuses.All(r => r.UserId != userId)),
        }).ToListAsync(ct);

        var relations = await data.RelationsOf(userId, rows.Select(r => r.Other.Id).ToList(), ct);
        return rows.Select(r =>
        {
            var friend = relations[r.Other.Id] == UserRelation.Friend;
            return new ChatView(r.Id,
                new Person(r.Other.Id, r.Other.UserName, r.Other.ProfilePicturePath,
                    friend && Presence.IsOnline(r.Other), friend ? Presence.LastSeen(r.Other) : null),
                r.Last, r.Unread, friend);
        }).ToArray();
    }
}
