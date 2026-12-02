using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Projects.Configurations;

public sealed class ProjectMembershipConfiguration : IEntityTypeConfiguration<ProjectMembership>
{
    public void Configure(EntityTypeBuilder<ProjectMembership> builder)
    {
        builder.ToTable("ProjectMemberships");

        // Composite PK
        builder.HasKey(x => new { x.ProjectId, x.UserId });

        builder.Property(x => x.ProjectId).HasColumnName("ProjectId");
        builder.Property(x => x.UserId).HasColumnName("UserId");
        builder.Property(x => x.AddedAt).HasColumnName("AddedAt").HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(x => x.AddedByUserId).HasColumnName("AddedByUserId").IsRequired();

        // FK to User
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        // FK to adding User
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.AddedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        // IX-09
        builder.HasIndex(x => new { x.UserId, x.ProjectId });
    }
}