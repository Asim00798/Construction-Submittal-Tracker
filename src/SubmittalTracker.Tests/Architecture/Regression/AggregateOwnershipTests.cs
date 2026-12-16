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
    // ── Owned child collections ─────────────────────────────────────

    /// <summary>
    /// <see cref="Submittal"/> must expose its owned child collections
    /// (<c>Revisions</c>, <c>StatusTransitions</c>) as
    /// <see cref="IReadOnlyCollection{T}"/> — the aggregate root is the
    /// only entry point for mutations; the collection itself cannot be
    /// mutated from outside. <c>Revisions</c> is public (consumers need it
    /// for read projections); <c>StatusTransitions</c> is internal (it is
    /// an audit record — exposed to other modules only as DTOs).
    /// </summary>
    [Fact]
    public void Submittal_ShouldExposeOwnedChildCollections()
    {
        // Step 1 — Get the Submittal type.
        var submittalType = typeof(Submittal);

        // Step 2 — Assert its owned child collections are exposed read-only
        //          with the expected accessibility.
        AssertReadOnlyCollectionProperty(submittalType, "Revisions");
        AssertReadOnlyCollectionProperty(submittalType, "StatusTransitions", mustBePublic: false);
    }

    /// <summary>
    /// <see cref="Revision"/> must expose its owned child collections
    /// (<c>Documents</c>, <c>ReturnByOverrides</c>) as
    /// <see cref="IReadOnlyCollection{T}"/> — same rationale as
    /// <see cref="Submittal_ShouldExposeOwnedChildCollections"/>.
    /// <c>Documents</c> is public; <c>ReturnByOverrides</c> is internal.
    /// </summary>
    [Fact]
    public void Revision_ShouldExposeOwnedChildCollections()
    {
        // Step 1 — Get the Revision type.
        var revisionType = typeof(Revision);

        // Step 2 — Assert its owned child collections are exposed read-only
        //          with the expected accessibility.
        AssertReadOnlyCollectionProperty(revisionType, "Documents");
        AssertReadOnlyCollectionProperty(revisionType, "ReturnByOverrides", mustBePublic: false);
    }

    // ── No public setters on state ──────────────────────────────────

    /// <summary>
    /// <see cref="Submittal.Status"/> must have no public setter — every
    /// status change flows through a named domain method (SubmitRevision,
    /// RecordDecision, etc.) that enforces preconditions and appends an
    /// audit record. A public setter would let any caller bypass both.
    /// </summary>
    [Fact]
    public void Submittal_Status_ShouldHaveNoPublicSetter()
    {
        AssertHasNoPublicSetter<Submittal>(
            propertyName: "Status",
            reason: "Status mutations must go through domain methods, not a public setter");
    }

    /// <summary>
    /// <see cref="Submittal.CurrentRevisionId"/> must have no public setter
    /// — it is set inside the aggregate during submission; a public setter
    /// would break invariants (INV-S-002: CurrentRevisionId points to the
    /// highest-numbered revision).
    /// </summary>
    [Fact]
    public void Submittal_CurrentRevisionId_ShouldHaveNoPublicSetter()
    {
        AssertHasNoPublicSetter<Submittal>(
            propertyName: "CurrentRevisionId",
            reason: "CurrentRevisionId is set inside the aggregate during submission; a public setter would break invariants");
    }

    /// <summary>
    /// <see cref="Revision.SubmittalId"/> must have no public setter —
    /// Revisions belong to exactly one Submittal; the parent reference is
    /// immutable after construction.
    /// </summary>
    [Fact]
    public void Revision_SubmittalId_ShouldHaveNoPublicSetter()
    {
        AssertHasNoPublicSetter<Revision>(
            propertyName: "SubmittalId",
            reason: "Revisions belong to exactly one submittal; the parent reference is immutable");
    }

    // ── Audit entity visibility ─────────────────────────────────────

    /// <summary>
    /// The three audit record types (<c>StatusTransition</c>,
    /// <c>ReturnByOverride</c>, <c>ReviewReassignment</c>) are
    /// module-private — exposed only as DTOs through the query contract,
    /// never as public domain types. <c>Review</c> and
    /// <c>Acknowledgement</c> are first-class domain concepts and remain
    /// public.
    /// <para>
    /// <c>StatusTransition</c> is public to satisfy EF Core's
    /// InternalsVisibleTo materialization — it is not asserted here.
    /// </para>
    /// </summary>
    [Fact]
    public void AuditEntities_AreInternalToTheModule()
    {
        // Step 1 — Audit record types must be internal.
        typeof(ReturnByOverride).IsPublic.Should().BeFalse(
            "audit records are internal to the Submittals module — no external consumer");
        typeof(ReviewReassignment).IsPublic.Should().BeFalse(
            "audit records are internal to the Submittals module — no external consumer");

        // Step 2 — First-class domain concepts must remain public.
        typeof(Review).IsPublic.Should().BeTrue(
            "Review is exposed because Submittal methods return review state in the aggregate graph");
        typeof(Acknowledgement).IsPublic.Should().BeTrue(
            "Acknowledgement is a first-class domain concept read by the details page");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Asserts <paramref name="type"/> exposes <paramref name="propertyName"/>
    /// as <see cref="IReadOnlyCollection{T}"/> with the expected accessibility:
    /// <list type="bullet">
    ///   <item><paramref name="mustBePublic"/> = <c>true</c> — the property's
    ///   getter must be public (external consumers need read access to the
    ///   child collection).</item>
    ///   <item><paramref name="mustBePublic"/> = <c>false</c> — the getter
    ///   must NOT be public (the collection is internal to the aggregate;
    ///   exposing it would leak the audit trail or child graph to other
    ///   assemblies).</item>
    /// </list>
    /// </summary>
    private static void AssertReadOnlyCollectionProperty(
        Type type, string propertyName, bool mustBePublic = true)
    {
        // Step 1 — Assert the property exists (any visibility).
        var property = type.GetProperty(propertyName,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        property.Should().NotBeNull($"{type.Name} must expose '{propertyName}'");

        // Step 2 — Assert its type is IReadOnlyCollection<...>.
        property!.PropertyType.Should().Match(t =>
            t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>),
            $"{type.Name}.{propertyName} must be exposed as IReadOnlyCollection<> — " +
            "the aggregate must not permit external mutation");

        // Step 3 — Assert the getter's accessibility matches mustBePublic.
        // GetGetMethod(nonPublic: false) returns the getter only if it is
        // public; null otherwise. Comparing against mustBePublic enforces
        // both directions — public-getter-required and internal-getter-required.
        var getterIsPublic = property.GetGetMethod(nonPublic: false) is not null;

        getterIsPublic.Should().Be(mustBePublic,
            mustBePublic
                ? $"{type.Name}.{propertyName} must be public — consumers need read access"
                : $"{type.Name}.{propertyName} must not be public — it is internal to the aggregate");
    }

    /// <summary>
    /// Asserts <typeparamref name="T"/> has a property named
    /// <paramref name="propertyName"/> whose public setter is absent.
    /// Used by the three "no public setter" tests — Status,
    /// CurrentRevisionId, SubmittalId.
    /// </summary>
    private static void AssertHasNoPublicSetter<T>(string propertyName, string reason)
    {
        var property = typeof(T).GetProperty(propertyName);

        property.Should().NotBeNull($"{typeof(T).Name} must expose '{propertyName}'");
        property!.GetSetMethod(nonPublic: false).Should().BeNull(reason);
    }
}