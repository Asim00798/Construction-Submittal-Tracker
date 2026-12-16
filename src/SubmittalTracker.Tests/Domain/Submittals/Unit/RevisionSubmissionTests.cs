using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Domain.Submittals.Unit;

public sealed class RevisionSubmissionTests
{
    [Fact]
    public void MarkSubmitted_ComputesReturnByDateAsSubmissionPlusProjectDays()
    {
        var test = TestData.Draft();
        test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));
        var submittedAt = TestData.Now;

        test.Submittal.SubmitRevision(test.SubmitterId, submittedAt, 14);

        test.Submittal.CurrentRevision.ReturnByDate.Should()
            .Be(DateOnly.FromDateTime(submittedAt.UtcDateTime).AddDays(14));
    }

    [Fact]
    public void MarkSubmitted_ClearsPlannedReturnByDate()
    {
        // Regression: planned date must not leak past submission. See ADR — INV-R-004.
        var test = TestData.Draft();
        test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));
        var plannedDate = TestData.Today.AddDays(30);
        test.Submittal.SetPlannedReturnByDate(plannedDate);

        test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14);

        test.Submittal.CurrentRevision.PlannedReturnByDate.Should().BeNull(
            "the planned date is consumed into ReturnByDate and cleared per INV-R-004");
    }

    [Fact]
    public void MarkSubmitted_WithPlannedDate_UsesPlannedDateAsReturnBy()
    {
        var test = TestData.Draft();
        test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));
        var plannedDate = TestData.Today.AddDays(21);
        test.Submittal.SetPlannedReturnByDate(plannedDate);

        test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14);

        test.Submittal.CurrentRevision.ReturnByDate.Should().Be(plannedDate);
    }

    [Fact]
    public void SubmitRevision_WithoutDocuments_Throws()
    {
        var test = TestData.Draft();

        var act = () => test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14);

        act.Should().Throw<InvariantViolationException>();
    }

    [Fact]
    public void AddDocument_ToSubmittedRevision_Throws()
    {
        var test = TestData.Submitted();

        var act = () => test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void SubmitSubsequentRevision_WithoutDocuments_Throws()
    {
        var test = TestData.RevisionRequired();

        var act = () => test.Submittal.SubmitRevision(test.SubmitterId, TestData.Now, 14);

        act.Should().Throw<InvariantViolationException>();
    }
}