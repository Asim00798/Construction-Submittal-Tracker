using System.Reflection;
using FluentAssertions;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Submittals.Entities.Reviews;
using Xunit;

namespace SubmittalTracker.Tests.Architecture.Regression;

/// <summary>
/// Locks in the aggregate-root discipline (Domain Model v1.2 §2.2 / ADR-0017).
/// Submittal is the sole entry point for mutations to its owned graph —
/// Revisions, Reviews, Acknowledgements, ReturnByOverrides, StatusTransitions.
/// Child entities are never mutated from outside the aggregate.
/// </summary>
public sealed class AggregateOwnershipTests
{
    [Fact]
    public void Submittal_ShouldExposeOwnedChildCollections()
    {
        // The aggregate root must publish its children as read-only collections —
        // mutations go through Submittal methods, never through the collection.
        var submittalType = typeof(Submittal);

        AssertReadOnlyCollectionProperty(submittalType, "Revisions");
        AssertReadOnlyCollectionProperty(submittalType, "StatusTransitions", mustBePublic: false);
    }

    [Fact]
    public void Revision_ShouldExposeOwnedChildCollections()
    {
        var revisionType = typeof(Revision);

        AssertReadOnlyCollectionProperty(revisionType, "Documents");
        AssertReadOnlyCollectionProperty(revisionType, "ReturnByOverrides", mustBePublic: false);
    }

    [Fact]
    public void Submittal_Status_ShouldHaveNoPublicSetter()
    {
        // Every status change flows through a named method (SubmitRevision,
        // RecordDecision, etc.) that enforces preconditions and appends an
        // audit record. A public setter would let any caller bypass both.
        var statusProperty = typeof(Submittal).GetProperty("Status");

        statusProperty.Should().NotBeNull();
        statusProperty!.GetSetMethod(nonPublic: false).Should().BeNull(
            "Status mutations must go through domain methods, not a public setter");
    }

    [Fact]
    public void Submittal_CurrentRevisionId_ShouldHaveNoPublicSetter()
    {
        var currentRevisionIdProperty = typeof(Submittal).GetProperty("CurrentRevisionId");

        currentRevisionIdProperty.Should().NotBeNull();
        currentRevisionIdProperty!.GetSetMethod(nonPublic: false).Should().BeNull(
            "CurrentRevisionId is set inside the aggregate during submission; a public setter would break invariants");
    }

    [Fact]
    public void Revision_SubmittalId_ShouldHaveNoPublicSetter()
    {
        var submittalIdProperty = typeof(Revision).GetProperty("SubmittalId");

        submittalIdProperty.Should().NotBeNull();
        submittalIdProperty!.GetSetMethod(nonPublic: false).Should().BeNull(
            "Revisions belong to exactly one submittal; the parent reference is immutable");
    }

    [Fact]
    public void AuditEntities_AreInternalToTheModule()
    {
        // StatusTransition, ReturnByOverride, ReviewReassignment are module-private
        // audit records — exposed only as DTOs through the query contract, never
        // as public types. (StatusTransition is public to satisfy EF Core's
        // InternalsVisibleTo materialization, but the other two are internal.)
        typeof(ReturnByOverride).IsPublic.Should().BeFalse();
        typeof(ReviewReassignment).IsPublic.Should().BeFalse();
        typeof(Review).IsPublic.Should().BeTrue(
            "Review is exposed because Submittal methods return review state in the aggregate graph");
        typeof(Acknowledgement).IsPublic.Should().BeTrue(
            "Acknowledgement is a first-class domain concept read by the details page");
    }

    private static void AssertReadOnlyCollectionProperty(
        Type type, string propertyName, bool mustBePublic = true)
    {
        var property = type.GetProperty(propertyName,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        property.Should().NotBeNull($"{type.Name} must expose '{propertyName}'");
        property!.PropertyType.Should().Match(t =>
            t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>),
            $"{type.Name}.{propertyName} must be exposed as IReadOnlyCollection<> — the aggregate must not permit external mutation");
    }
}