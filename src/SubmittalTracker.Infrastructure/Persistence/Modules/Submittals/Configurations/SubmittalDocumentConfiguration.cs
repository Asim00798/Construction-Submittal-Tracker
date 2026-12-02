using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.FileStorage.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Configurations;

public sealed class SubmittalDocumentConfiguration : IEntityTypeConfiguration<SubmittalDocument>
{
    public void Configure(EntityTypeBuilder<SubmittalDocument> builder)
    {
        builder.ToTable("SubmittalDocuments");

        // Own PK and columns
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("DocumentId").ValueGeneratedNever();
        builder.Property(d => d.RevisionId).HasColumnName("RevisionId").IsRequired();

        // FileReference VO → single FileId column.
        builder.Property(d => d.File)
            .HasConversion(f => f.FileId, g => FileReference.Create(g))
            .HasColumnName("FileId")
            .IsRequired();

        // Audit fields (mapped to UploadedAt / UploadedByUserId per Data Model §3.2)
        builder.Property(d => d.CreatedAt).HasColumnName("UploadedAt").HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(d => d.CreatedByUserId).HasColumnName("UploadedByUserId").IsRequired();

        // FK to StoredFile. The converted FileReference property doubles as the
        // FK source — its provider-side type is Guid, matching StoredFile.FileId.
        // Restrict prevents deleting a StoredFile row that is still referenced.
        builder.HasOne<StoredFile>()
            .WithMany()
            .HasForeignKey(d => d.File)
            .HasConstraintName("FK_SubmittalDocuments_Files")
            .OnDelete(DeleteBehavior.Restrict);

        // NON-PARENT FK: SubmittalDocument.CreatedByUserId → Users
        // (The Revision→Document FK is declared in RevisionConfiguration; do NOT redeclare here.)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        // Index
        builder.HasIndex(d => d.RevisionId);
    }
}