using FluentAssertions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Regression;

/// <summary>
/// Locks in the fix for INV-R-004 — PlannedReturnByDate must be cleared on
/// submission so it never appears on a persisted submitted revision. The bug
/// was originally an invariant violation (CC-19 would have caught it at the
/// database, but only as a Check-constraint failure, not a domain exception).
/// </summary>
public sealed class PlannedReturnByDateLeakTests
{
    [Fact]
    public void InitialSubmission_WithPlannedDate_ClearsPlannedField()
    {
        // Step 1 — Arrange: draft submittal with a document and a planned date.
        var test = CreateDraftWithDocumentAndPlannedDate();

        // Step 2 — Act: submit the initial revision.
        test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14);

        // Step 3 — Assert: the planned date is cleared (INV-R-004).
        AssertPlannedDateCleared(test.Submittal);
    }

    [Fact]
    public void SubsequentSubmission_WithPlannedDate_ClearsPlannedField()
    {
        // Step 1 — Arrange: submittal in RevisionRequired — revision 1 got R&R,
        //          revision 2 is being submitted now.
        //
        //          Note: revisions 2+ cannot carry a planned date —
        //          SetPlannedReturnByDate requires Draft, and Draft is only
        //          reachable on the initial revision. So this test verifies the
        //          planned field is null after the subsequent submission path
        //          too (INV-R-004 applies regardless of path), but the "clear"
        //          behavior isn't literally exercised — there was nothing to
        //          clear. See test name concern in refactor notes.
        var test = TestData.RevisionRequired();
        var newDocs = new[] { FileReference.Create(Guid.NewGuid()) };

        // Step 2 — Act: submit revision 2 with new documents.
        test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14, newDocs);

        // Step 3 — Assert: the planned date is null (INV-R-004).
        AssertPlannedDateCleared(test.Submittal);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Creates a Draft submittal with one document attached and a planned
    /// Return-By date set 30 days in the future. That is the precondition for
    /// exercising the "planned date gets cleared at submission" behavior —
    /// without a planned date to begin with, the test would be vacuous.
    /// </summary>
    private static TestSubmittal CreateDraftWithDocumentAndPlannedDate()
    {
        var test = TestData.Draft();
        test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));
        test.Submittal.SetPlannedReturnByDate(TestData.Today.AddDays(30));
        return test;
    }

    /// <summary>
    /// Asserts the current revision's <c>PlannedReturnByDate</c> is null.
    /// INV-R-004: planned dates are consumed at submission and never
    /// persisted on a submitted revision.
    /// </summary>
    private static void AssertPlannedDateCleared(Submittal submittal) =>
        submittal.CurrentRevision.PlannedReturnByDate.Should().BeNull(
            "INV-R-004: planned Return-By date must be consumed at submission " +
            "and never persist on a submitted revision");
}