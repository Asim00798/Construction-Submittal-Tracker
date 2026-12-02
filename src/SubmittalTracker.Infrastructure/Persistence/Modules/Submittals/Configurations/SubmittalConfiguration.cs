using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.Persistence.Configurations;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

public sealed class SubmittalConfiguration : BaseEntityConfiguration<Submittal>
{
    public override void Configure(EntityTypeBuilder<Submittal> builder)
    {
        base.Configure(builder);

        builder.ToTable("Submittals");

        // Primary key column is SubmittalId (Data Model §3.2), backed by BaseEntity.Id.
        builder.Property(s => s.Id).HasColumnName("SubmittalId");

        builder.Property(s => s.ProjectId).HasColumnName("ProjectId").IsRequired();
        builder.Property(s => s.SpecSectionId).HasColumnName("SpecSectionId").IsRequired();
        builder.Property(s => s.ResponsibleCompanyId).HasColumnName("ResponsibleCompanyId").IsRequired();

        builder.Property(s => s.Type)
            .HasConversion<string>()
            .HasColumnName("Type")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(s => s.Title)
            .HasColumnName("Title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.Status)
            .HasConversion<string>()
            .HasColumnName("Status")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(s => s.CurrentRevisionId)
            .HasColumnName("CurrentRevisionId")
            .IsRequired(false);

        builder.Property(s => s.ClosedAt)
            .HasColumnName("ClosedAt")
            .HasColumnType("datetimeoffset(7)")
            .IsRequired(false);

        // SubmittalNumber VO → two columns (NumberSpecSectionCode, NumberSequence).
        // Nested ComplexProperty for SpecSectionCode.Code.
        builder.ComplexProperty(s => s.Number, nb =>
        {
            nb.Property(n => n.Sequence)
                .HasColumnName("NumberSequence")
                .IsRequired();

            nb.ComplexProperty(n => n.SpecSectionCode, scb =>
            {
                scb.Property(sc => sc.Code)
                    .HasColumnName("NumberSpecSectionCode")
                    .HasMaxLength(8)
                    .IsRequired();
            });
        });

        // Aggregate children.
        builder.HasMany(s => s.Revisions)
            .WithOne()
            .HasForeignKey(r => r.SubmittalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(typeof(StatusTransition), "StatusTransitions")
                .WithOne()
                .HasForeignKey(nameof(StatusTransition.SubmittalId))
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

        builder.Navigation(s => s.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation("StatusTransitions").UsePropertyAccessMode(PropertyAccessMode.Field);

        // FK-08, FK-09, FK-10 (aggregate root references)
        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(s => s.ProjectId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<SpecSection>()
            .WithMany()
            .HasForeignKey(s => s.SpecSectionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<ResponsibleCompany>()
            .WithMany()
            .HasForeignKey(s => s.ResponsibleCompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        // FK-12 (created-by)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        // FK-11 — circular FK to Revisions (nullable, three-step insert per EX-01)
        builder.HasOne<Revision>()
            .WithMany()
            .HasForeignKey(s => s.CurrentRevisionId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false)
            .HasConstraintName("FK_Submittals_Revisions_CurrentRevisionId");

        // UC-06
        builder.HasIndex("ProjectId", "Number.SpecSectionCode.Code", "NumberSequence")
                .IsUnique()
                .HasDatabaseName("UX_Submittals_Project_Number");

        // IX-11, IX-12, IX-13, IX-14
        builder.HasIndex(s => new { s.ProjectId, s.Status })
            .IncludeProperties(s => new { s.Title, s.CurrentRevisionId, s.ClosedAt });

        builder.HasIndex(s => s.Status).IncludeProperties(s => new { s.ProjectId });
        builder.HasIndex(s => s.SpecSectionId);
        builder.HasIndex(s => s.ResponsibleCompanyId);

        // CC-11, CC-12, CC-13, CC-14, CC-15
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_Submittals_Type",
                "[Type] IN ('ShopDrawing','ProductData','Sample','Mockup','OAndM','Warranty','Certification')");

            tb.HasCheckConstraint("CK_Submittals_Status",
                "[Status] IN ('Draft','Submitted','UnderReview','Approved'," +
                "'AwaitingAcknowledgement','Closed','RevisionRequired','Rejected','Withdrawn','Abandoned')");

            tb.HasCheckConstraint("CK_Submittals_NumberSequence",
                "[NumberSequence] >= 1");

            tb.HasCheckConstraint("CK_Submittals_NumberSpecSectionCode",
                "[NumberSpecSectionCode] LIKE '[0-9][0-9] [0-9][0-9] [0-9][0-9]'");

            tb.HasCheckConstraint("CK_Submittals_ClosedAt",
                "([Status] IN ('Approved','Closed','Rejected','Withdrawn','Abandoned') AND [ClosedAt] IS NOT NULL) OR " +
                "([Status] NOT IN ('Approved','Closed','Rejected','Withdrawn','Abandoned') AND [ClosedAt] IS NULL)");
        });

        ConfigureRowVersion(builder);
    }
}