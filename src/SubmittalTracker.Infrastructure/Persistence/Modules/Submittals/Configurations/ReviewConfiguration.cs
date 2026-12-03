using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Reviews;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.Persistence.Configurations;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

public sealed class ReviewConfiguration : BaseEntityConfiguration<Review>
{
    public override void Configure(EntityTypeBuilder<Review> builder)
    {
        base.Configure(builder);

        builder.ToTable("Reviews");

        builder.Property(r => r.Id).HasColumnName("ReviewId");

        builder.Property(r => r.ReviewerUserId).HasColumnName("ReviewerUserId").IsRequired();
        builder.Property(r => r.AssignedByUserId).HasColumnName("AssignedByUserId").IsRequired();
        builder.Property(r => r.AssignedAt).HasColumnName("AssignedAt").HasColumnType("datetimeoffset(7)").IsRequired();

        builder.Property(r => r.Decision)
            .HasConversion<string>()
            .HasColumnName("Decision")
            .HasMaxLength(30)
            .IsRequired(false);

        builder.Property(r => r.Comments).HasColumnName("Comments").HasMaxLength(4000).IsRequired(false);
        builder.Property(r => r.DecidedAt).HasColumnName("DecidedAt").HasColumnType("datetimeoffset(7)").IsRequired(false);

        // The RevisionId shadow property and its implicit unique index are created
        // by RevisionConfiguration's HasOne(r => r.Review).HasForeignKey<Review>("RevisionId").

        // Own children (Review → ReviewReassignment).
        // Review.Reassignments is internal — EF's convention does not discover internal
        // navigations, so the string-name overload registers the navigation explicitly.
        // This must match the string in builder.Navigation(...) below.
        builder.HasMany<ReviewReassignment>("Reassignments")
            .WithOne()
            .HasForeignKey(rr => rr.ReviewId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation("Reassignments").UsePropertyAccessMode(PropertyAccessMode.Field);

        // NON-PARENT FKs to Users
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.ReviewerUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.AssignedByUserId).OnDelete(DeleteBehavior.NoAction);

        // Indexes
        builder.HasIndex(r => r.ReviewerUserId)
            .HasFilter("[Decision] IS NULL")
            .HasDatabaseName("IX_Reviews_Reviewer_Undecided");
        builder.HasIndex(r => new { r.Decision, r.DecidedAt });

        // Check constraints
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_Reviews_Decision",
                "[Decision] IS NULL OR [Decision] IN ('Approved','ApprovedAsNoted','ReviseAndResubmit','Rejected')");
            tb.HasCheckConstraint("CK_Reviews_Comments",
                "([Decision] IN ('ReviseAndResubmit','Rejected') AND [Comments] IS NOT NULL AND LEN(TRIM([Comments])) > 0) OR " +
                "([Decision] NOT IN ('ReviseAndResubmit','Rejected') OR [Decision] IS NULL)");
            tb.HasCheckConstraint("CK_Reviews_DecidedAt",
                "([Decision] IS NULL AND [DecidedAt] IS NULL) OR " +
                "([Decision] IS NOT NULL AND [DecidedAt] IS NOT NULL)");
        });

        ConfigureRowVersion(builder);
    }
}