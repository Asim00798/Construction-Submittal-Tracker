using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Infrastructure.FileStorage.Entities;

namespace SubmittalTracker.Infrastructure.FileStorage.Configurations;

public sealed class StoredFileConfiguration : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("Files");

        builder.HasKey(f => f.FileId);
        builder.Property(f => f.FileId).HasColumnName("FileId").ValueGeneratedNever();

        builder.Property(f => f.FileName)
            .HasColumnName("FileName")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(f => f.ContentType)
            .HasColumnName("ContentType")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(f => f.SizeBytes)
            .HasColumnName("SizeBytes")
            .IsRequired();

        builder.Property(f => f.StoragePath)
            .HasColumnName("StoragePath")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(f => f.FileDescription)
            .HasColumnName("FileDescription")
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(f => f.CreatedAt)
            .HasColumnName("CreatedAt")
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        builder.Property(f => f.CreatedByUserId)
            .HasColumnName("CreatedByUserId")
            .IsRequired(false);

        // UX_Files_StoragePath — File Storage Design v2.0 §4.2
        builder.HasIndex(f => f.StoragePath)
            .IsUnique()
            .HasDatabaseName("UX_Files_StoragePath");
    }
}