using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Reviews;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.Persistence.Configurations;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

public sealed class RevisionConfiguration : BaseEntityConfiguration<Revision>
{
    public override void Configure(EntityTypeBuilder<Revision> builder)
    {
        base.Configure(builder);

        builder.ToTable("Revisions");

        builder.Property(r => r.Id).HasColumnName("RevisionId");

        // Own columns
        builder.Property(r => r.SubmittalId).HasColumnName("SubmittalId").IsRequired();
        builder.Property(r => r.RevisionNumber).HasColumnName("RevisionNumber").IsRequired();
        builder.Property(r => r.SubmittedAt).HasColumnName("SubmittedAt").HasColumnType("datetimeoffset(7)").IsRequired(false);
        builder.Property(r => r.SubmittedByUserId).HasColumnName("SubmittedByUserId").IsRequired(false);
        builder.Property(r => r.ReturnByDate).HasColumnName("ReturnByDate").HasColumnType("date").IsRequired(false);
        builder.Property(r => r.PlannedReturnByDate).HasColumnName("PlannedReturnByDate").HasColumnType("date").IsRequired(false);

        // Own children (Revision → SubmittalDocument, ReturnByOverride, Review, Acknowledgement).
        // The cascade delete behavior for each child is declared here (Revision is the parent
        // for those relationships). The child configs do NOT redeclare it.
        builder.HasMany(r => r.Documents)
            .WithOne()
            .HasForeignKey(d => d.RevisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany<ReturnByOverride>()
            .WithOne()
            .HasForeignKey(o => o.RevisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Review)
                .WithOne()
                .HasForeignKey<Review>("RevisionId")     //string — targets shadow property
                .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Acknowledgement)
            .WithOne()
            .HasForeignKey<Acknowledgement>(a => a.RevisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(r => r.Documents).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation("ReturnByOverrides").UsePropertyAccessMode(PropertyAccessMode.Field);

        // NON-PARENT FK: Revision.SubmittedByUserId → Users
        // (The Submittal→Revision FK is declared in SubmittalConfiguration; do NOT redeclare here.)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.SubmittedByUserId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(r => new { r.SubmittalId, r.RevisionNumber }).IsUnique();
        builder.HasIndex(r => r.ReturnByDate).IncludeProperties(r => new { r.SubmittalId, r.SubmittedAt });
        builder.HasIndex(r => new { r.SubmittedByUserId, r.SubmittedAt });

        // Check constraints
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_Revisions_RevisionNumber", "[RevisionNumber] >= 1");
            tb.HasCheckConstraint("CK_Revisions_SubmissionConsistency",
                "([SubmittedAt] IS NULL AND [SubmittedByUserId] IS NULL) OR " +
                "([SubmittedAt] IS NOT NULL AND [SubmittedByUserId] IS NOT NULL)");
            tb.HasCheckConstraint("CK_Revisions_ReturnByDate",
                "[ReturnByDate] IS NULL OR [SubmittedAt] IS NULL OR " +
                "[ReturnByDate] >= CAST([SubmittedAt] AS DATE)");
            tb.HasCheckConstraint("CK_Revisions_PlannedReturnByDate",
                "[PlannedReturnByDate] IS NULL OR [SubmittedAt] IS NULL");
        });

        ConfigureRowVersion(builder);
    }
}