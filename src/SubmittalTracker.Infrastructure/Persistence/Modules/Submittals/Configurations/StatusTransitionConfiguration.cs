using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

internal sealed class StatusTransitionConfiguration : IEntityTypeConfiguration<StatusTransition>
{
    public void Configure(EntityTypeBuilder<StatusTransition> builder)
    {
        builder.ToTable("StatusTransitions");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("TransitionId").ValueGeneratedNever();

        builder.Property(t => t.SubmittalId).HasColumnName("SubmittalId").IsRequired();
        builder.Property(t => t.RevisionId).HasColumnName("RevisionId").IsRequired(false);

        builder.Property(t => t.FromStatus).HasConversion<string>().HasColumnName("FromStatus").HasMaxLength(30).IsRequired();
        builder.Property(t => t.ToStatus).HasConversion<string>().HasColumnName("ToStatus").HasMaxLength(30).IsRequired();

        builder.Property(t => t.ChangedByUserId).HasColumnName("ChangedByUserId").IsRequired();
        builder.Property(t => t.ChangedAt).HasColumnName("ChangedAt").HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(t => t.Reason).HasColumnName("Reason").HasMaxLength(500).IsRequired(false);

        // See AcknowledgementConfiguration — Ignore base audit fields; the
        // business-meaningful columns are ChangedAt / ChangedByUserId.
        builder.Ignore(t => t.CreatedAt);
        builder.Ignore(t => t.CreatedByUserId);

        // FK-28 (Submittal, CASCADE — set via SubmittalConfiguration aggregate HasMany)
        // FK-29 (Revision, NO ACTION to avoid second cascade path)
        builder.HasOne<Revision>()
            .WithMany()
            .HasForeignKey(t => t.RevisionId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        // FK-30
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.ChangedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        // IX-25, IX-26
        builder.HasIndex(t => new { t.SubmittalId, t.ChangedAt });
        builder.HasIndex(t => t.ChangedAt);

        // CC-25, CC-26
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_StatusTransitions_FromToDiffer",
                "[FromStatus] <> [ToStatus]");

            tb.HasCheckConstraint("CK_StatusTransitions_ReasonForTermination",
                "([ToStatus] IN ('Withdrawn','Abandoned') AND [Reason] IS NOT NULL AND LEN(TRIM([Reason])) > 0) OR " +
                "([ToStatus] NOT IN ('Withdrawn','Abandoned'))");
        });
    }
}