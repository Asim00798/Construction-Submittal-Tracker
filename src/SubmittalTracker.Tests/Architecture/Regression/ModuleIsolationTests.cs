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
    /// <summary>
    /// Submittal must reference Project by ID only — no <c>Project</c>
    /// navigation property, and a <c>ProjectId</c> Guid property present
    /// (Module Design §2.4 / XMR-02).
    /// </summary>
    [Fact]
    public void Submittal_HasNoObjectReferenceToProject()
    {
        AssertNoObjectPropertyOfType<Submittal, Project>();
        AssertHasGuidProperty<Submittal>("ProjectId");
    }

    /// <summary>
    /// Submittal must reference SpecSection by ID only — no
    /// <c>SpecSection</c> navigation property, and a <c>SpecSectionId</c>
    /// Guid property present.
    /// </summary>
    [Fact]
    public void Submittal_HasNoObjectReferenceToSpecSection()
    {
        AssertNoObjectPropertyOfType<Submittal, SpecSection>();
        AssertHasGuidProperty<Submittal>("SpecSectionId");
    }

    /// <summary>
    /// Submittal must reference ResponsibleCompany by ID only — no
    /// <c>ResponsibleCompany</c> navigation property, and a
    /// <c>ResponsibleCompanyId</c> Guid property present.
    /// </summary>
    [Fact]
    public void Submittal_HasNoObjectReferenceToResponsibleCompany()
    {
        AssertNoObjectPropertyOfType<Submittal, ResponsibleCompany>();
        AssertHasGuidProperty<Submittal>("ResponsibleCompanyId");
    }

    /// <summary>
    /// ProjectMembership must reference User by ID only — no <c>User</c>
    /// navigation property, and a <c>UserId</c> Guid property present.
    /// </summary>
    [Fact]
    public void ProjectMembership_HasNoObjectReferenceToUser()
    {
        AssertNoObjectPropertyOfType<ProjectMembership, User>();
        AssertHasGuidProperty<ProjectMembership>("UserId");
    }

    /// <summary>
    /// ProjectSpecSection must reference SpecSection by ID only — no
    /// <c>SpecSection</c> navigation property, and a <c>SpecSectionId</c>
    /// Guid property present.
    /// </summary>
    [Fact]
    public void ProjectSpecSection_HasNoObjectReferenceToSpecSection()
    {
        AssertNoObjectPropertyOfType<ProjectSpecSection, SpecSection>();
        AssertHasGuidProperty<ProjectSpecSection>("SpecSectionId");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Asserts no property on <typeparamref name="TSource"/> (public,
    /// protected, internal, or private) is of type
    /// <typeparamref name="TTarget"/> or <c>ICollection&lt;TTarget&gt;</c>.
    /// <para>
    /// Reflects over <see cref="BindingFlags.Public"/>,
    /// <see cref="BindingFlags.NonPublic"/> and
    /// <see cref="BindingFlags.Instance"/> — captures private setters,
    /// private backing properties, and internal navigation in addition to
    /// the public surface.
    /// </para>
    /// <para>
    /// The check is intentionally narrow: exact type equality on
    /// <typeparamref name="TTarget"/> and <c>ICollection&lt;TTarget&gt;</c>.
    /// Collection interfaces like <c>IReadOnlyList&lt;TTarget&gt;</c> are not
    /// checked — for a violation to slip past this test, the entity would
    /// have to declare a navigation collection as one of those interfaces
    /// instead of <c>ICollection&lt;T&gt;</c>. Not a concern in practice
    /// (aggregates declare child collections, not cross-module references —
    /// the latter are ID-only by design), but worth knowing the check's
    /// boundary.
    /// </para>
    /// </summary>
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

    /// <summary>
    /// Asserts the given property exists on <typeparamref name="T"/> and is
    /// of type <see cref="Guid"/> — the shape XMR-02 requires for a
    /// cross-module reference identifier.
    /// </summary>
    private static void AssertHasGuidProperty<T>(string propertyName)
    {
        var property = typeof(T).GetProperty(propertyName);

        property.Should().NotBeNull($"{typeof(T).Name} must expose '{propertyName}' as its cross-module reference");
        property!.PropertyType.Should().Be(typeof(Guid),
            $"'{propertyName}' must be a Guid — cross-module references are identifier-only");
    }
}