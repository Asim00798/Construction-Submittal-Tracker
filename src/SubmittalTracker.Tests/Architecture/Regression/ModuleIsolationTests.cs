using System.Reflection;
using FluentAssertions;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Users.Entities;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Regression;

/// <summary>
/// Locks in Module Design §2.4 / Domain Design XMR-02 — cross-module references
/// are by ID only. A Submittal holds a <c>ProjectId : Guid</c>, never a
/// <c>Project</c> navigation property. Object navigation across modules would
/// silently couple the aggregate graphs and defeat the modular boundary.
/// </summary>
public sealed class ModuleIsolationTests
{
    [Fact]
    public void Submittal_HasNoObjectReferenceToProject()
    {
        AssertNoObjectPropertyOfType<Submittal, Project>();
        AssertHasGuidProperty<Submittal>("ProjectId");
    }

    [Fact]
    public void Submittal_HasNoObjectReferenceToSpecSection()
    {
        AssertNoObjectPropertyOfType<Submittal, SpecSection>();
        AssertHasGuidProperty<Submittal>("SpecSectionId");
    }

    [Fact]
    public void Submittal_HasNoObjectReferenceToResponsibleCompany()
    {
        AssertNoObjectPropertyOfType<Submittal, ResponsibleCompany>();
        AssertHasGuidProperty<Submittal>("ResponsibleCompanyId");
    }

    [Fact]
    public void ProjectMembership_HasNoObjectReferenceToUser()
    {
        AssertNoObjectPropertyOfType<ProjectMembership, User>();
        AssertHasGuidProperty<ProjectMembership>("UserId");
    }

    [Fact]
    public void ProjectSpecSection_HasNoObjectReferenceToSpecSection()
    {
        AssertNoObjectPropertyOfType<ProjectSpecSection, SpecSection>();
        AssertHasGuidProperty<ProjectSpecSection>("SpecSectionId");
    }

    private static void AssertNoObjectPropertyOfType<TSource, TTarget>()
    {
        var forbiddenType = typeof(TTarget);

        var offending = typeof(TSource)
            .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(p => p.PropertyType == forbiddenType || p.PropertyType == typeof(ICollection<TTarget>))
            .Select(p => p.Name)
            .ToArray();

        offending.Should().BeEmpty(
            $"{typeof(TSource).Name} must reference {typeof(TTarget).Name} by ID only — object navigation crosses module boundaries and violates Module Design §2.4");
    }

    private static void AssertHasGuidProperty<T>(string propertyName)
    {
        var property = typeof(T).GetProperty(propertyName);

        property.Should().NotBeNull($"{typeof(T).Name} must expose '{propertyName}' as its cross-module reference");
        property!.PropertyType.Should().Be(typeof(Guid),
            $"'{propertyName}' must be a Guid — cross-module references are identifier-only");
    }
}