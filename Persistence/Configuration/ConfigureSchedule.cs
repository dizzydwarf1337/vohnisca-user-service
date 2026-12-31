using Domain.Models.Schedule;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

// No foreign keys to the users: a campaign may be told of before the user it names.
public class ConfigureSchedule :
    IEntityTypeConfiguration<Party>,
    IEntityTypeConfiguration<PartyMember>,
    IEntityTypeConfiguration<SessionSeries>,
    IEntityTypeConfiguration<PlannedSession>,
    IEntityTypeConfiguration<SessionAnswer>,
    IEntityTypeConfiguration<SessionPoll>,
    IEntityTypeConfiguration<PollOption>,
    IEntityTypeConfiguration<PollVote>,
    IEntityTypeConfiguration<BusyTime>,
    IEntityTypeConfiguration<Job>
{
    public void Configure(EntityTypeBuilder<Party> builder)
    {
        builder.HasKey(p => p.CampaignId);
        builder.Property(p => p.CampaignId).ValueGeneratedNever();
        builder.Property(p => p.Title).HasMaxLength(255);
        builder.HasMany(p => p.Members).WithOne().HasForeignKey(m => m.CampaignId);
    }

    public void Configure(EntityTypeBuilder<PartyMember> builder)
    {
        builder.HasKey(m => new { m.CampaignId, m.UserId });
        builder.HasIndex(m => m.UserId);
        builder.Ignore(m => m.Plays);
    }

    public void Configure(EntityTypeBuilder<SessionSeries> builder)
    {
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.TimeZone).HasMaxLength(64);
        builder.Ignore(s => s.Weekdays).Ignore(s => s.Over);
        builder.ComplexProperty(s => s.Terms, Terms);
        builder.HasOne(s => s.Party).WithMany().HasForeignKey(s => s.CampaignId);
    }

    public void Configure(EntityTypeBuilder<PlannedSession> builder)
    {
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.TimeZone).HasMaxLength(64);
        builder.Property(s => s.CancelReason).HasMaxLength(500);
        builder.Ignore(s => s.EndsAt).Ignore(s => s.AnswerBy);
        builder.ComplexProperty(s => s.Terms, Terms);
        builder.HasIndex(s => new { s.CampaignId, s.StartsAt });
        builder.HasIndex(s => new { s.CampaignId, s.PlanId });
        // session-played names only the table.
        builder.HasIndex(s => s.GameSessionId);
        builder.HasOne(s => s.Party).WithMany().HasForeignKey(s => s.CampaignId);
        builder.HasOne(s => s.Series).WithMany().HasForeignKey(s => s.SeriesId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(s => s.Answers).WithOne().HasForeignKey(a => a.SessionId);
    }

    public void Configure(EntityTypeBuilder<SessionAnswer> builder)
    {
        builder.HasKey(a => new { a.SessionId, a.UserId });
        builder.HasIndex(a => a.UserId);
        builder.Property(a => a.Comment).HasMaxLength(300);
    }

    public void Configure(EntityTypeBuilder<SessionPoll> builder)
    {
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Title).HasMaxLength(120);
        builder.Property(p => p.Notes).HasMaxLength(2000);
        builder.Property(p => p.TimeZone).HasMaxLength(64);
        builder.HasIndex(p => new { p.CampaignId, p.State });
        builder.HasOne(p => p.Party).WithMany().HasForeignKey(p => p.CampaignId);
        builder.HasMany(p => p.Options).WithOne().HasForeignKey(o => o.PollId);
    }

    public void Configure(EntityTypeBuilder<PollOption> builder)
    {
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.HasMany(o => o.Votes).WithOne().HasForeignKey(v => v.OptionId);
    }

    public void Configure(EntityTypeBuilder<PollVote> builder)
    {
        builder.HasKey(v => new { v.OptionId, v.UserId });
        builder.HasIndex(v => v.UserId);
    }

    public void Configure(EntityTypeBuilder<BusyTime> builder)
    {
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.Note).HasMaxLength(200);
        builder.HasIndex(b => new { b.UserId, b.From });
    }

    public void Configure(EntityTypeBuilder<Job> builder)
    {
        builder.Property(j => j.Id).ValueGeneratedNever();
        builder.Property(j => j.Error).HasMaxLength(500);
        builder.HasIndex(j => new { j.Kind, j.SubjectId, j.Arg }).IsUnique();
        builder.HasIndex(j => j.SubjectId);
        // What the runner looks for.
        builder.HasIndex(j => j.DueAt).HasFilter("\"DoneAt\" IS NULL");
    }

    private static void Terms<T>(ComplexPropertyBuilder<T> terms) where T : SessionTerms
    {
        terms.Property(t => t.Title).HasMaxLength(120);
        terms.Property(t => t.Notes).HasMaxLength(2000);
        terms.Property(t => t.Place).HasMaxLength(300);
    }
}
