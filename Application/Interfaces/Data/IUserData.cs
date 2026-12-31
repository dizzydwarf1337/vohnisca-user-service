using Domain.Models.Chats;
using Domain.Models.Notifications;
using Domain.Models.Play;
using Domain.Models.Schedule;
using Domain.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace Application.Interfaces.Data;

// The tables and one save for all that a handler changed, where a repository's save for each entity would leave half
// of it done.
public interface IUserData
{
    DbSet<User> Users { get; }
    DbSet<FriendRequest> FriendRequests { get; }
    DbSet<UserBlock> UserBlocks { get; }
    DbSet<UserVote> UserVotes { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationSettings> NotificationSettings { get; }
    DbSet<NotificationEvent> NotificationEvents { get; }
    DbSet<Chat> Chats { get; }
    DbSet<Message> Messages { get; }
    DbSet<MessageReadStatus> MessageReadStatuses { get; }
    DbSet<PlayedSession> PlayedSessions { get; }
    DbSet<TableSeat> TableSeats { get; }
    DbSet<Party> Parties { get; }
    DbSet<PartyMember> PartyMembers { get; }
    DbSet<SessionSeries> SessionSeries { get; }
    DbSet<PlannedSession> PlannedSessions { get; }
    DbSet<SessionAnswer> SessionAnswers { get; }
    DbSet<SessionPoll> SessionPolls { get; }
    DbSet<PollVote> PollVotes { get; }
    DbSet<BusyTime> BusyTimes { get; }
    DbSet<Job> Jobs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
