using Domain.Models.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class ConfigureUserVotes : IEntityTypeConfiguration<UserVote>
{
    public void Configure(EntityTypeBuilder<UserVote> builder)
    {
        builder.HasKey(v => new { v.VoterId, v.TargetId, v.Role });
        // The rating is counted from it.
        builder.HasIndex(v => v.TargetId);
        builder.HasOne<User>().WithMany().HasForeignKey(v => v.VoterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(v => v.TargetId).OnDelete(DeleteBehavior.Cascade);
    }
}
