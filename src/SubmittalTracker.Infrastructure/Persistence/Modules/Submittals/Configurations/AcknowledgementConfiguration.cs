using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Submittals.Entities.Reviews;
using SubmittalTracker.Domain.Users.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

public sealed class AcknowledgementConfiguration : IEntityTypeConfiguration<Acknowledgement>
{
    public void Configure(EntityTypeBuilder<Acknowledgement> builder)
    {
        builder.ToTable("Acknowledgements");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("AcknowledgementId").ValueGeneratedNever();

        builder.Property(a => a.RevisionId).HasColumnName("RevisionId").IsRequired();
        builder.Property(a => a.AcknowledgedByUserId).HasColumnName("AcknowledgedByUserId").IsRequired();
        builder.Property(a => a.AcknowledgedAt).HasColumnName("AcknowledgedAt").HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(a => a.Comments).HasColumnName("Comments").HasMaxLength(2000).IsRequired(false);

        // Acknowledgement inherits BaseEntity (CreatedAt, CreatedByUserId), but its
        // business-meaningful audit columns are AcknowledgedAt and AcknowledgedByUserId.
        // Ignore the base fields to avoid schema drift (Data Model v1.1 does not
        // define CreatedAt/CreatedByUserId on this table).
        builder.Ignore(a => a.CreatedAt);
        builder.Ignore(a => a.CreatedByUserId);

        // NON-PARENT FK: Acknowledgement.AcknowledgedByUserId → Users
        // (The Revision→Acknowledgement FK is declared in RevisionConfiguration; do NOT redeclare here.)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.AcknowledgedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        // Unique: one acknowledgement per revision
        builder.HasIndex(a => a.RevisionId).IsUnique();
    }
}