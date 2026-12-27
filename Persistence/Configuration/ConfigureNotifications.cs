using System.Text.Json;
using Domain.Models.Notifications;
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