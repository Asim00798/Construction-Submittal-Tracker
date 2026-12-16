using System.Reflection;
using FluentAssertions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Regression;

/// <summary>
/// Locks in the FileId-only <see cref="FileReference"/> design that emerged
/// from the File Storage Design v2.0 amendment. The original ADR-0007
/// declared a 5-field value object; the domain has since been reduced to a
/// single identifier. Reintroducing metadata fields onto the domain VO would
/// re-couple the domain to storage concerns — the bug this test guards against.
/// </summary>
public sealed class FileReferenceShapeTests
{
    /// <summary>
    /// The metadata property names that must NOT appear on
    /// <see cref="SubmittalDocument"/>. Each represents a storage-shape
    /// concern owned by the Infrastructure <c>StoredFile</c> entity
    /// (File Storage Design v2.0 §4.2) — not by the domain entity that
    /// references files by ID only.
    /// </summary>
    private static readonly string[] ForbiddenMetadataPropertyNames =
    {
        "FileName",
        "ContentType",
        "SizeBytes",
        "StoragePath",
        "FileDescription",
    };

    // ── FileReference shape ─────────────────────────────────────────

    /// <summary>
    /// <see cref="FileReference"/> must expose exactly one public instance
    /// property — <c>FileId</c> of type <see cref="Guid"/>. Any additional
    /// property would re-couple the domain to the storage capability
    /// (File Storage Design v2.0's domain-minimalism principle).
    /// </summary>
    [Fact]
    public void FileReference_HasExactlyOneProperty_FileId()
    {
        // Step 1 — Assert exactly one public instance property exists.
        var properties = typeof(FileReference)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance);

        properties.Should().HaveCount(1,
            "FileReference is a pure file-identity value object — metadata " +
            "belongs to the storage capability (File Storage Design v2.0)");

        // Step 2 — Assert that property is FileId of type Guid.
        AssertPropertyExistsWithType<FileReference>(
            propertyName: "FileId",
            expectedType: typeof(Guid),
            reason: "FileId is the file-identity reference");
    }

    // ── SubmittalDocument shape ─────────────────────────────────────

    /// <summary>
    /// <see cref="SubmittalDocument"/> must NOT expose any of the
    /// storage-shaped metadata properties (FileName, ContentType, etc.) —
    /// those live on the Infrastructure <c>StoredFile</c> entity, not on
    /// the domain entity.
    /// </summary>
    [Fact]
    public void SubmittalDocument_ExposesOnlyFileReference_NoMetadataProperties()
    {
        // Step 1 — For each forbidden metadata property, verify its absence.
        foreach (var forbidden in ForbiddenMetadataPropertyNames)
        {
            AssertPropertyIsAbsent<SubmittalDocument>(
                propertyName: forbidden,
                reason: "file metadata lives on the Infrastructure StoredFile entity");
        }
    }

    /// <summary>
    /// <see cref="SubmittalDocument"/> must still reference files — via the
    /// <see cref="FileReference"/> domain value object, not via a bare Guid
    /// or a direct <c>StoredFile</c> reference.
    /// </summary>
    [Fact]
    public void SubmittalDocument_StillReferencesFileViaValueObject()
    {
        // Step 1 — Assert the File property exists with the domain VO type.
        AssertPropertyExistsWithType<SubmittalDocument>(
            propertyName: "File",
            expectedType: typeof(FileReference),
            reason: "SubmittalDocument references files through the FileReference value object");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Asserts <typeparamref name="T"/> exposes a public instance property
    /// named <paramref name="propertyName"/> of type
    /// <paramref name="expectedType"/>. Used by both <see cref="FileReference"/>
    /// shape checks and the <see cref="SubmittalDocument"/> file-reference
    /// check — centralizes the reflection-lookup + type-check pattern.
    /// </summary>
    private static void AssertPropertyExistsWithType<T>(
        string propertyName,
        Type expectedType,
        string reason)
    {
        var property = typeof(T).GetProperty(propertyName);

        property.Should().NotBeNull(
            $"{typeof(T).Name} must expose '{propertyName}' — {reason}");
        property!.PropertyType.Should().Be(expectedType,
            $"'{propertyName}' must be of type {expectedType.Name} — {reason}");
    }

    /// <summary>
    /// Asserts <typeparamref name="T"/> does not expose a property named
    /// <paramref name="propertyName"/>. Used inside the forbidden-metadata
    /// loop — centralizes the absence-check pattern and the message format.
    /// </summary>
    private static void AssertPropertyIsAbsent<T>(string propertyName, string reason)
    {
        typeof(T).GetProperty(propertyName).Should().BeNull(
            $"{typeof(T).Name} must not carry '{propertyName}' — {reason}");
    }
}