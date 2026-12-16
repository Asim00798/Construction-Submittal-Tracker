using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class InvariantsTests
{
    [Fact]
    public void Create_WithEmptyTitle_Throws()
    {
        var act = () => Submittal.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            SubmittalType.ShopDrawing, TestData.NextNumber(), "");

        act.Should().Throw<InvariantViolationException>();
    }

    [Fact]
    public void Create_WithEmptyProjectId_Throws()
    {
        var act = () => Submittal.Create(
            Guid.Empty, Guid.NewGuid(), Guid.NewGuid(),
            SubmittalType.ShopDrawing, TestData.NextNumber(), "Title");

        act.Should().Throw<InvariantViolationException>();
    }

    [Fact]
    public void Create_WithInvalidType_Throws()
    {
        var act = () => Submittal.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            (SubmittalType)999, TestData.NextNumber(), "Title");

        act.Should().Throw<InvariantViolationException>();
    }

    [Fact]
    public void Create_InitializesWithExactlyOneRevisionInDraft()
    {
        var test = TestData.Draft();

        test.Submittal.Revisions.Should().HaveCount(1);
        test.Submittal.Revisions.Single().SubmittedAt.Should().BeNull();
        test.Submittal.Status.Should().Be(SubmittalStatus.Draft);
    }
}