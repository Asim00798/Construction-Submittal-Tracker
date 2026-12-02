using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Infrastructure.Persistence.Configurations;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.SpecSections.Configurations;

public sealed class SpecSectionConfiguration : BaseEntityConfiguration<SpecSection>
{
    public override void Configure(EntityTypeBuilder<SpecSection> builder)
    {
        base.Configure(builder);

        builder.ToTable("SpecSections");

        builder.Property(s => s.Id).HasColumnName("SpecSectionId");

        builder.Property(s => s.Code)
            .HasConversion(
                c => c.Code,
                v => SpecSectionCode.Create(v))
            .HasColumnName("Code")
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(s => s.Title)
            .HasColumnName("Title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.Status)
            .HasConversion<string>()
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired();

        // UC-02
        builder.HasIndex(s => s.Code).IsUnique();

        // IX-04
        builder.HasIndex(s => s.Status).IncludeProperties(s => new { s.Code, s.Title });

        // CC-04, CC-05
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_SpecSections_Status",
                "[Status] IN ('Active','Archived')");

            tb.HasCheckConstraint("CK_SpecSections_CodeFormat",
                "[Code] LIKE '[0-9][0-9] [0-9][0-9] [0-9][0-9]'");
        });

        ConfigureRowVersion(builder);
    }
}