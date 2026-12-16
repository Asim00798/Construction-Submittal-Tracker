using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Regression;

/// <summary>
/// Every terminal status must reject every transition. The five terminal
/// statuses (Approved, Closed, Rejected, Withdrawn, Abandoned — Domain
/// Model §6.4) each allow no outgoing transition; a regression that allowed
/// e.g. "Rejected → Approved" would silently corrupt the audit trail and
/// break the business rule that Rejected requires a new submittal.
/// </summary>
public sealed class TerminalStatusImmutabilityTests
{
    /// <summary>
    /// One entry per terminal status. Each factory produces a fresh
    /// <see cref="TestSubmittal"/> in that terminal state so a test can
    /// attempt a transition against it. The state name appears in the
    /// failure message — so a Theory failure identifies which status failed.
    /// </summary>
    public static TheoryData<string, Func<TestSubmittal>> TerminalStateFactories => new()
    {
        { nameof(TestData.Approved), TestData.Approved },
        { nameof(TestData.Closed), TestData.Closed },
        { nameof(TestData.Rejected), TestData.Rejected },
        { nameof(TestData.Withdrawn), TestData.Withdrawn },
        { nameof(TestData.Abandoned), TestData.Abandoned },
    };

    // ── Transition attempts from terminal states ────────────────────
    //
    // Each test attempts one operation against every terminal status. The
    // operation is legal in principle — it succeeds when the submittal is
    // in the right pre-state — but from a terminal status the domain must
    // refuse it with InvalidStateTransitionException.

    [Theory]
    [MemberData(nameof(TerminalStateFactories))]
    public void SubmitRevision_FromTerminal_Throws(
        string stateName, Func<TestSubmittal> factory)
    {
        // Step 1 — Arrange: build a submittal in the given terminal state.
        var test = factory();

        // Step 2 — Act: attempt to submit a revision.
        var act = () => test.Submittal.SubmitRevision(
            test.SubmitterId, TestData.Now, 14,
            new[] { FileReference.Create(Guid.NewGuid()) });

        // Step 3 — Assert: the domain rejects the transition.
        AssertTerminalRejectsTransition(stateName, act);
    }

    [Theory]
    [MemberData(nameof(TerminalStateFactories))]
    public void RecordDecision_FromTerminal_Throws(
        string stateName, Func<TestSubmittal> factory)
    {
        // Step 1 — Arrange: build a submittal in the given terminal state.
        var test = factory();

        // Step 2 — Act: attempt to record a decision.
        var act = () => test.Submittal.RecordDecision(
            test.ReviewerId, ReviewDecision.Approved, null, TestData.Now);

        // Step 3 — Assert: the domain rejects the transition.
        AssertTerminalRejectsTransition(stateName, act);
    }

    [Theory]
    [MemberData(nameof(TerminalStateFactories))]
    public void AssignReviewer_FromTerminal_Throws(
        string stateName, Func<TestSubmittal> factory)
    {
        // Step 1 — Arrange: build a submittal in the given terminal state.
        var test = factory();

        // Step 2 — Act: attempt to assign a reviewer.
        var act = () => test.Submittal.AssignReviewer(
            Guid.NewGuid(), test.PmId, TestData.Now);

        // Step 3 — Assert: the domain rejects the transition.
        AssertTerminalRejectsTransition(stateName, act);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Asserts that attempting the transition from a terminal state throws
    /// <see cref="InvalidStateTransitionException"/>. Centralized so the
    /// failure message is consistent across every transition test — the
    /// state name identifies which of the five terminal statuses failed.
    /// </summary>
    private static void AssertTerminalRejectsTransition(string stateName, Action transition) =>
        transition.Should().Throw<InvalidStateTransitionException>(
            $"{stateName} is terminal — no transition is legal from it");
}