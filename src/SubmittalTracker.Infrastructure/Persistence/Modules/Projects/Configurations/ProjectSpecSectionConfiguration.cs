using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Projects.Configurations;

public sealed class ProjectSpecSectionConfiguration : IEntityTypeConfiguration<ProjectSpecSection>
{
    public void Configure(EntityTypeBuilder<ProjectSpecSection> builder)
    {
        builder.ToTable("ProjectSpecSections");

        // Composite PK
        builder.HasKey(x => new { x.ProjectId, x.SpecSectionId });

        builder.Property(x => x.ProjectId).HasColumnName("ProjectId");
        builder.Property(x => x.SpecSectionId).HasColumnName("SpecSectionId");
        builder.Property(x => x.SelectedAt).HasColumnName("SelectedAt").HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(x => x.SelectedByUserId).HasColumnName("SelectedByUserId").IsRequired();

        // FK to SpecSection — NO ACTION (Project cascade handles ProjectId)
        builder.HasOne<SpecSection>()
            .WithMany()
            .HasForeignKey(x => x.SpecSectionId)
            .OnDelete(DeleteBehavior.NoAction);

        // FK to User
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.SelectedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        // IX-08
        builder.HasIndex(x => new { x.SpecSectionId, x.ProjectId });
    }
}