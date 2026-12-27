using Domain.Models.Play;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

// No foreign keys to the users: a session may be told of before the user it names.
public class ConfigurePlay : IEntityTypeConfiguration<PlayedSession>
{
    public void Configure(EntityTypeBuilder<PlayedSession> builder)
    {
        builder.HasKey(p => new { p.UserId, p.SessionId });
        builder.HasIndex(p => p.SessionId);
        builder.Property(p => p.CampaignTitle).HasMaxLength(255);
    }

    public class Seats : IEntityTypeConfiguration<TableSeat>
    {
        public void Configure(EntityTypeBuilder<TableSeat> builder)
        {
            builder.HasKey(s => new { s.UserId, s.SessionId });
            builder.HasIndex(s => s.SessionId);
            builder.Property(s => s.CampaignTitle).HasMaxLength(255);
        }
    }
}
