using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

internal sealed class ReviewReassignmentConfiguration : IEntityTypeConfiguration<ReviewReassignment>
{
    public void Configure(EntityTypeBuilder<ReviewReassignment> builder)
    {
        builder.ToTable("ReviewReassignments");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("ReassignmentId").ValueGeneratedNever();

        builder.Property(r => r.ReviewId).HasColumnName("ReviewId").IsRequired();
        builder.Property(r => r.PriorReviewerUserId).HasColumnName("PriorReviewerUserId").IsRequired();
        builder.Property(r => r.NewReviewerUserId).HasColumnName("NewReviewerUserId").IsRequired();
        builder.Property(r => r.ReassignedByUserId).HasColumnName("ReassignedByUserId").IsRequired();
        builder.Property(r => r.ReassignedAt).HasColumnName("ReassignedAt").HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(r => r.Reason).HasColumnName("Reason").HasMaxLength(500).IsRequired(false);

        // See AcknowledgementConfiguration — Ignore base audit fields; the
        // business-meaningful columns are ReassignedAt / ReassignedByUserId.
        builder.Ignore(r => r.CreatedAt);
        builder.Ignore(r => r.CreatedByUserId);

        // FKs to Users — NO ACTION
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.PriorReviewerUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.NewReviewerUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.ReassignedByUserId).OnDelete(DeleteBehavior.NoAction);

        // IX-22
        builder.HasIndex(r => new { r.ReviewId, r.ReassignedAt });

        // CC-27
        builder.ToTable(tb =>
            tb.HasCheckConstraint("CK_ReviewReassignments_PriorVsNew",
                "[PriorReviewerUserId] <> [NewReviewerUserId]"));
    }
}