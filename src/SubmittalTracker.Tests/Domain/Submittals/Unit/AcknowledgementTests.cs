using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class AcknowledgementTests
{
    [Fact]
    public void Acknowledge_FromAwaitingAck_Succeeds()
    {
        var test = TestData.ApprovedAsNoted();

        test.Submittal.Acknowledge(test.SubmitterId, "understood", TestData.Now);

        test.Submittal.Status.Should().Be(SubmittalStatus.Closed);
        test.Submittal.ClosedAt.Should().Be(TestData.Now);
    }

    [Fact]
    public void Acknowledge_FromApproved_Throws()
    {
        // Approved is terminal. Acknowledgement applies only to ApprovedAsNoted.
        var test = TestData.Approved();

        var act = () => test.Submittal.Acknowledge(test.SubmitterId, "note", TestData.Now);

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void Acknowledge_Twice_Throws()
    {
        var test = TestData.Closed();

        var act = () => test.Submittal.Acknowledge(test.SubmitterId, "again", TestData.Now);

        act.Should().Throw<InvalidStateTransitionException>();
    }
}