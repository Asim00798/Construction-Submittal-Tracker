using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

internal sealed class ReturnByOverrideConfiguration : IEntityTypeConfiguration<ReturnByOverride>
{
    public void Configure(EntityTypeBuilder<ReturnByOverride> builder)
    {
        builder.ToTable("ReturnByOverrides");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).HasColumnName("OverrideId").ValueGeneratedNever();

        builder.Property(o => o.RevisionId).HasColumnName("RevisionId").IsRequired();
        builder.Property(o => o.PriorReturnByDate).HasColumnName("PriorReturnByDate").HasColumnType("date").IsRequired(false);
        builder.Property(o => o.NewReturnByDate).HasColumnName("NewReturnByDate").HasColumnType("date").IsRequired();
        builder.Property(o => o.Reason).HasColumnName("Reason").HasMaxLength(500).IsRequired(false);
        builder.Property(o => o.OverriddenByUserId).HasColumnName("OverriddenByUserId").IsRequired();
        builder.Property(o => o.OverriddenAt).HasColumnName("OverriddenAt").HasColumnType("datetimeoffset(7)").IsRequired();

        // See AcknowledgementConfiguration — Ignore base audit fields; the
        // business-meaningful columns are OverriddenAt / OverriddenByUserId.
        builder.Ignore(o => o.CreatedAt);
        builder.Ignore(o => o.CreatedByUserId);

        // NON-PARENT FK: ReturnByOverride.OverriddenByUserId → Users
        // (The Revision→ReturnByOverride FK is declared in RevisionConfiguration; do NOT redeclare here.)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(o => o.OverriddenByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(o => new { o.RevisionId, o.OverriddenAt });

        builder.ToTable(tb =>
            tb.HasCheckConstraint("CK_ReturnByOverrides_PriorVsNew",
                "[PriorReturnByDate] IS NULL OR [NewReturnByDate] <> [PriorReturnByDate]"));
    }
}