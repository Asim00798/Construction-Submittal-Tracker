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
    [Fact]
    public void FileReference_HasExactlyOneProperty_FileId()
    {
        var properties = typeof(FileReference)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance);

        properties.Should().HaveCount(1,
            "FileReference is a pure file-identity value object — metadata belongs to the storage capability (File Storage Design v2.0)");

        properties[0].Name.Should().Be("FileId");
        properties[0].PropertyType.Should().Be(typeof(Guid));
    }

    [Fact]
    public void SubmittalDocument_ExposesOnlyFileReference_NoMetadataProperties()
    {
        // Any of these properties appearing on SubmittalDocument would indicate
        // a regression: storage-shaped metadata has leaked into the domain.
        var forbiddenPropertyNames = new[]
        {
            "FileName",
            "ContentType",
            "SizeBytes",
            "StoragePath",
            "FileDescription",
        };

        var documentType = typeof(SubmittalDocument);
        foreach (var forbidden in forbiddenPropertyNames)
        {
            documentType.GetProperty(forbidden).Should().BeNull(
                $"SubmittalDocument must not carry '{forbidden}' — file metadata lives on the Infrastructure StoredFile entity");
        }
    }

    [Fact]
    public void SubmittalDocument_StillReferencesFileViaValueObject()
    {
        // The counterpart check: the domain file reference must still exist.
        var fileProperty = typeof(SubmittalDocument).GetProperty("File");

        fileProperty.Should().NotBeNull();
        fileProperty!.PropertyType.Should().Be(typeof(FileReference),
            "SubmittalDocument references files through the FileReference value object");
    }
}