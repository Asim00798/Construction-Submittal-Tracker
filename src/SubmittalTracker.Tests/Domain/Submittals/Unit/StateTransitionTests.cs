using FluentAssertions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class StateTransitionTests
{
    [Fact]
    public void SubmitInitial_FromDraft_TransitionsToSubmitted()
    {
        var test = TestData.Draft();
        test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));

        test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14);

        test.Submittal.Status.Should().Be(SubmittalStatus.Submitted);
    }

    [Fact]
    public void AssignReviewer_FromSubmitted_TransitionsToUnderReview()
    {
        var test = TestData.Submitted();
        var reviewerId = Guid.NewGuid();

        test.Submittal.AssignReviewer(reviewerId, test.PmId, TestData.Now);

        test.Submittal.Status.Should().Be(SubmittalStatus.UnderReview);
    }

    [Theory]
    [InlineData(ReviewDecision.Approved, SubmittalStatus.Approved, null)]
    [InlineData(ReviewDecision.ApprovedAsNoted, SubmittalStatus.AwaitingAcknowledgement, "notes")]
    [InlineData(ReviewDecision.ReviseAndResubmit, SubmittalStatus.RevisionRequired, "fix")]
    [InlineData(ReviewDecision.Rejected, SubmittalStatus.Rejected, "wrong")]
    public void RecordDecision_FromUnderReview_TransitionsToExpectedStatus(
        ReviewDecision decision, SubmittalStatus expected, string? comments)
    {
        var test = TestData.UnderReview();

        test.Submittal.RecordDecision(test.ReviewerId, decision, comments, TestData.Now);

        test.Submittal.Status.Should().Be(expected);
    }

    [Fact]
    public void Acknowledge_FromAwaitingAck_TransitionsToClosed()
    {
        var test = TestData.ApprovedAsNoted();

        test.Submittal.Acknowledge(test.SubmitterId, "noted", TestData.Now);

        test.Submittal.Status.Should().Be(SubmittalStatus.Closed);
        test.Submittal.ClosedAt.Should().Be(TestData.Now);
    }

    [Fact]
    public void Withdraw_FromDraft_TransitionsToWithdrawn()
    {
        var test = TestData.Draft();

        test.Submittal.Withdraw("scope change", test.SubmitterId, TestData.Now);

        test.Submittal.Status.Should().Be(SubmittalStatus.Withdrawn);
    }

    [Fact]
    public void Abandon_FromRevisionRequired_TransitionsToAbandoned()
    {
        var test = TestData.RevisionRequired();

        test.Submittal.Abandon("not pursuing", test.SubmitterId, TestData.Now);

        test.Submittal.Status.Should().Be(SubmittalStatus.Abandoned);
    }

    [Fact]
    public void SubmitSubsequentRevision_FromRevisionRequired_TransitionsToSubmitted()
    {
        var test = TestData.RevisionRequired();
        var newDocs = new[] { FileReference.Create(Guid.NewGuid()) };

        test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14, newDocs);

        test.Submittal.Status.Should().Be(SubmittalStatus.Submitted);
        test.Submittal.Revisions.Should().HaveCount(2);
    }
}