using Application.Interfaces.Data;
using Domain.Models.Chats;
using Domain.Models.Notifications;
using Domain.Models.Play;
using Domain.Models.Users;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Persistence.Configuration;

namespace Persistence.Database;

public class VohniscaDbContext : DbContext, IUserData
{
    public VohniscaDbContext(DbContextOptions<VohniscaDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Chat> Chats { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<MessageAttachment> MessageAttachments { get; set; }
    public DbSet<MessageReadStatus> MessageReadStatuses { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<FriendRequest> FriendRequests { get; set; }
    public DbSet<UserBlock> UserBlocks { get; set; }
    public DbSet<PlayedSession> PlayedSessions { get; set; }
    public DbSet<TableSeat> TableSeats { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new ConfigureUsers());
        modelBuilder.ApplyConfiguration(new ConfigureChats());
        modelBuilder.ApplyConfiguration(new ConfigureMessages());
        modelBuilder.ApplyConfiguration(new ConfigureMessageAttachments());
        modelBuilder.ApplyConfiguration(new ConfigureMessageReadStatuses());
        modelBuilder.ApplyConfiguration(new ConfigureNotifications());
        modelBuilder.ApplyConfiguration(new ConfigureFriendRequests());
        modelBuilder.ApplyConfiguration(new ConfigureUserBlocks());
        modelBuilder.ApplyConfiguration(new ConfigurePlay());
        modelBuilder.ApplyConfiguration(new ConfigurePlay.Seats());

        // The bus outbox (InfrastructureConfig): events saved with what they tell of.
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}