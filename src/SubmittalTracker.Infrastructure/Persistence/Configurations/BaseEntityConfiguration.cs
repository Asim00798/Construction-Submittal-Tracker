using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Shared.Abstractions;

namespace SubmittalTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Base configuration for every domain entity deriving from <see cref="BaseEntity"/>.
/// Configures the primary key and audit fields.
/// <para>
/// RowVersion is NOT configured here — only mutable aggregate roots need it
/// (Project, SpecSection, ResponsibleCompany, User, Submittal, Revision, Review).
/// Immutable entities (audit records, associations, documents, acknowledgements)
/// configure nothing beyond the base.
/// </para>
/// </summary>
public abstract class BaseEntityConfiguration<TEntity> : IEntityTypeConfiguration<TEntity>
    where TEntity : BaseEntity
{
    public virtual void Configure(EntityTypeBuilder<TEntity> builder)
    {
        // Primary key — Id is generated in BaseEntity (Guid.NewGuid()) so the
        // domain owns identity. ValueGeneratedNever prevents EF from overwriting.
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("Id")
            .ValueGeneratedNever();

        // Audit fields — set by BaseEntityAuditInterceptor.
        builder.Property(e => e.CreatedAt)
            .HasColumnName("CreatedAt")
            .HasColumnType("datetimeoffset(7)")
            .IsRequired();

        builder.Property(e => e.CreatedByUserId)
            .HasColumnName("CreatedByUserId")
            .HasColumnType("uniqueidentifier")
            .IsRequired(false);
    }

    /// <summary>
    /// Adds a rowversion concurrency token. Call from configurations of mutable
    /// aggregate roots only (per Data Model EX-06).
    /// </summary>
    protected static void ConfigureRowVersion(EntityTypeBuilder<TEntity> builder)
    {
        builder.Property<byte[]>("RowVersion")
            .HasColumnName("RowVersion")
            .IsRowVersion()
            .IsConcurrencyToken();
    }
}