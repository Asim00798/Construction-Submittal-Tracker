using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.Persistence.Configurations;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Projects.Configurations;

public sealed class ProjectConfiguration : BaseEntityConfiguration<Project>
{
    public override void Configure(EntityTypeBuilder<Project> builder)
    {
        base.Configure(builder);

        builder.ToTable("Projects");

        builder.Property(p => p.Id).HasColumnName("ProjectId");

        builder.Property(p => p.Number)
            .HasColumnName("Number")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(p => p.Name)
            .HasColumnName("Name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.DefaultReviewPeriodDays)
            .HasColumnName("DefaultReviewPeriodDays")
            .IsRequired();

        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired();

        // Aggregate children — access via private backing fields.
        builder.HasMany(p => p.SpecSections)
            .WithOne()
            .HasForeignKey(s => s.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Memberships)
            .WithOne()
            .HasForeignKey(m => m.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.SpecSections).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(p => p.Memberships).UsePropertyAccessMode(PropertyAccessMode.Field);

        // UC-01
        builder.HasIndex(p => p.Number).IsUnique();

        // IX-02
        builder.HasIndex(p => p.Status).IncludeProperties(p => new { p.Name });

        // FK-01
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(p => p.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        // CC-01, CC-02, CC-03
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_Projects_DefaultReviewPeriodDays",
                "[DefaultReviewPeriodDays] >= 1");

            tb.HasCheckConstraint("CK_Projects_Status",
                "[Status] IN ('Active','Archived')");

            tb.HasCheckConstraint("CK_Projects_Number_NotEmpty",
                "LEN(TRIM([Number])) > 0");
        });

        ConfigureRowVersion(builder);
    }
}