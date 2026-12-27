using System.Text.Json;
using Domain.Models.Notifications;
using Domain.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class ConfigureNotifications : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Title)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(n => n.Content)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(n => n.CreatedAt)
            .IsRequired();

        builder.Property(n => n.Args).HasColumnType("jsonb").HasConversion(
            a => JsonSerializer.Serialize(a, JsonSerializerOptions.Default),
            a => JsonSerializer.Deserialize<Dictionary<string, string>>(a, JsonSerializerOptions.Default),
            // Never changed once it is written.
            new ValueComparer<Dictionary<string, string>?>((a, b) => ReferenceEquals(a, b), a => a == null ? 0 : a.Count, a => a));

        builder.Property(n => n.Code).HasMaxLength(100);
        builder.Property(n => n.EventArgs).HasColumnType("jsonb");
        builder.Property(n => n.Link).HasMaxLength(500);
        builder.HasIndex(n => n.MailDueAt).HasFilter("\"MailDueAt\" IS NOT NULL AND \"MailedAt\" IS NULL");

        builder.HasIndex(n => n.UserId);
        builder.HasIndex(n => n.SubjectId);
        builder.HasIndex(n => new { n.UserId, n.IsRead });
        builder.HasIndex(n => new { n.UserId, n.CreatedAt });

        builder.HasOne(n => n.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(n => n.Actor)
            .WithMany()
            .HasForeignKey(n => n.ActorId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ConfigureNotificationSettings : IEntityTypeConfiguration<NotificationSettings>
{
    public void Configure(EntityTypeBuilder<NotificationSettings> builder)
    {
        builder.HasKey(s => s.UserId);
        builder.HasIndex(s => s.MailKey).IsUnique();
        builder.HasOne<User>().WithOne().HasForeignKey<NotificationSettings>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ConfigureNotificationEvents : IEntityTypeConfiguration<NotificationEvent>
{
    public void Configure(EntityTypeBuilder<NotificationEvent> builder)
    {
        // The person too: one event may be sent apart to different people, each with their own args.
        builder.HasKey(e => new { e.EventId, e.UserId });
        builder.Property(e => e.EventId).HasMaxLength(100);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
