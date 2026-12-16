using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class ReviewReassignmentTests
{
    [Fact]
    public void Reassign_BeforeDecision_Succeeds()
    {
        var test = TestData.UnderReview();
        var newReviewer = Guid.NewGuid();

        test.Submittal.ReassignReviewer(newReviewer, test.PmId, TestData.Now, "capacity");

        test.Submittal.CurrentRevision.Review!.ReviewerUserId.Should().Be(newReviewer);
    }

    [Fact]
    public void Reassign_ToSameReviewer_Throws()
    {
        var test = TestData.UnderReview();

        var act = () => test.Submittal.ReassignReviewer(
            test.ReviewerId, test.PmId, TestData.Now, reason: null);

        act.Should().Throw<InvariantViolationException>()
            .WithMessage("*differ*");
    }

    [Fact]
    public void Reassign_AfterDecision_Throws()
    {
        var test = TestData.Approved();
        var newReviewer = Guid.NewGuid();

        var act = () => test.Submittal.ReassignReviewer(newReviewer, test.PmId, TestData.Now, reason: null);

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void Reassign_AppendsAuditRecord()
    {
        var test = TestData.UnderReview();
        var newReviewer = Guid.NewGuid();

        test.Submittal.ReassignReviewer(newReviewer, test.PmId, TestData.Now, "capacity");

        // Audit records are internal; verify indirectly via the domain state.
        test.Submittal.CurrentRevision.Review!.Reassignments.Should().NotBeEmpty(
            "a reassignment must append an audit record per ADR-0011");
    }
}