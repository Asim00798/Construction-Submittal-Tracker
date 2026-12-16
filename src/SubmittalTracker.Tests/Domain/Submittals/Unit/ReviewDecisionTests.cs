using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class ReviewDecisionTests
{
    [Theory]
    [InlineData(ReviewDecision.ReviseAndResubmit)]
    [InlineData(ReviewDecision.Rejected)]
    public void RecordDecision_WithRequiredCommentsMissing_Throws(ReviewDecision decision)
    {
        var test = TestData.UnderReview();

        var act = () => test.Submittal.RecordDecision(test.ReviewerId, decision, comments: null, TestData.Now);

        act.Should().Throw<InvariantViolationException>()
            .WithMessage("*comment*");
    }

    [Theory]
    [InlineData(ReviewDecision.Approved)]
    [InlineData(ReviewDecision.ApprovedAsNoted)]
    public void RecordDecision_WithCommentsOptionalMissing_Succeeds(ReviewDecision decision)
    {
        var test = TestData.UnderReview();

        var act = () => test.Submittal.RecordDecision(test.ReviewerId, decision, comments: null, TestData.Now);

        act.Should().NotThrow();
    }

    [Fact]
    public void RecordDecision_ByNonAssignedReviewer_Throws()
    {
        var test = TestData.UnderReview();
        var wrongReviewer = Guid.NewGuid();

        var act = () => test.Submittal.RecordDecision(wrongReviewer, ReviewDecision.Approved, null, TestData.Now);

        act.Should().Throw<PreconditionFailedException>();
    }

    [Fact]
    public void RecordDecision_Twice_Throws()
    {
        var test = TestData.UnderReview();
        test.Submittal.RecordDecision(test.ReviewerId, ReviewDecision.Approved, null, TestData.Now);

        var act = () => test.Submittal.RecordDecision(test.ReviewerId, ReviewDecision.Approved, null, TestData.Now);

        act.Should().Throw<InvalidStateTransitionException>(
            "the decision is recorded at most once per revision (INV-RV-001)");
    }
}