using FluentAssertions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Regression;

/// <summary>
/// The aggregate's <c>CurrentRevision</c> getter falls back to the highest-
/// numbered revision when <c>CurrentRevisionId</c> is null (the initial-revision
/// case per Data Model EX-01). Consumers — Application DTOs and Web view
/// models — rely on this. If the fallback ever silently breaks, dozens of
/// downstream behaviors break with it.
/// </summary>
public sealed class CurrentRevisionResolutionTests
{
    [Fact]
    public void CurrentRevision_AfterCreation_ResolvesToInitialRevision()
    {
        // Step 1 — Arrange: a fresh Draft submittal. CurrentRevisionId is null
        //          (per Data Model EX-01 — the fallback resolves it in-memory
        //          until the first SaveChanges assigns the FK).
        var test = TestData.Draft();

        // Step 2 — Assert: the current revision resolves to revision 1 — the
        //          highest-numbered revision (and the only one).
        AssertCurrentRevisionNumber(test.Submittal, expectedNumber: 1);
    }

    [Fact]
    public void CurrentRevision_AfterSubsequentSubmission_ResolvesToHighestNumbered()
    {
        // Step 1 — Arrange: a submittal in RevisionRequired — revision 1 got
        //          an R&R decision, so revision 2 is now owed.
        var test = TestData.RevisionRequired();

        // Step 2 — Act: submit revision 2 with new documents.
        SubmitSubsequentRevision(test);

        // Step 3 — Assert: the current revision is now revision 2 — the
        //          highest-numbered revision.
        AssertCurrentRevisionNumber(test.Submittal, expectedNumber: 2);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Submits the submittal's next revision — the
    /// RevisionRequired → Submitted transition. Creates revision N+1 via
    /// <c>Submittal.SubmitRevision</c> and attaches one new document.
    /// </summary>
    private static void SubmitSubsequentRevision(TestSubmittal test)
    {
        var newDocuments = new[] { FileReference.Create(Guid.NewGuid()) };
        test.Submittal.SubmitRevision(
            test.SubmitterId, TestData.Now, 14, newDocuments);
    }

    /// <summary>
    /// Asserts <c>CurrentRevision</c> resolves to the given revision number.
    /// The <c>NotBeNull</c> check produces a clear failure message if the
    /// aggregate's fallback ever stops resolving — a null
    /// <c>CurrentRevision</c> would otherwise surface as an unfriendly
    /// NullReferenceException on the <c>RevisionNumber</c> access.
    /// </summary>
    private static void AssertCurrentRevisionNumber(Submittal submittal, int expectedNumber)
    {
        submittal.CurrentRevision.Should().NotBeNull(
            "the aggregate must always resolve a current revision — the " +
            "highest-numbered one when CurrentRevisionId is null (EX-01)");
        submittal.CurrentRevision.RevisionNumber.Should().Be(expectedNumber);
    }
}