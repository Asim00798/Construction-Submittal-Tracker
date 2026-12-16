using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class WithdrawalAbandonmentTests
{
    [Fact]
    public void Withdraw_FromDraft_Succeeds()
    {
        var test = TestData.Draft();

        test.Submittal.Withdraw("scope change", test.SubmitterId, TestData.Now);

        test.Submittal.Status.Should().Be(SubmittalStatus.Withdrawn);
    }

    [Fact]
    public void Withdraw_FromSubmitted_Throws()
    {
        var test = TestData.Submitted();

        var act = () => test.Submittal.Withdraw("change", test.SubmitterId, TestData.Now);

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Withdraw_WithoutReason_Throws(string? reason)
    {
        var test = TestData.Draft();

        var act = () => test.Submittal.Withdraw(reason!, test.SubmitterId, TestData.Now);

        act.Should().Throw<InvariantViolationException>();
    }

    [Fact]
    public void Abandon_FromRevisionRequired_Succeeds()
    {
        var test = TestData.RevisionRequired();

        test.Submittal.Abandon("not pursuing", test.SubmitterId, TestData.Now);

        test.Submittal.Status.Should().Be(SubmittalStatus.Abandoned);
    }

    [Fact]
    public void Abandon_FromDraft_Throws()
    {
        var test = TestData.Draft();

        var act = () => test.Submittal.Abandon("not pursuing", test.SubmitterId, TestData.Now);

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void Abandon_WithoutReason_Throws()
    {
        var test = TestData.RevisionRequired();

        var act = () => test.Submittal.Abandon("", test.SubmitterId, TestData.Now);

        act.Should().Throw<InvariantViolationException>();
    }
}