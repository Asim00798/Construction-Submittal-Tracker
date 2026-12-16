using FluentAssertions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Submittals.Regression;

/// <summary>
/// Regression for the null CurrentRevisionId bug. The Submit button was hidden
/// on Draft submittals because <c>documentCount</c> was computed from a
/// revision with IsCurrent=false. The DTO's CurrentRevisionId fallback (in the
/// query service) and the aggregate's CurrentRevision getter (in the domain)
/// both handle the null case — this test proves the domain behavior end-to-end.
/// </summary>
public sealed class CurrentRevisionIdFallbackTests
{
    [Fact]
    public void CurrentRevisionId_IsNullAfterDraftCreation()
    {
        // The domain leaves CurrentRevisionId null for initial revisions —
        // the fallback is the responsibility of the query service projection.
        var test = TestData.Draft();

        test.Submittal.CurrentRevisionId.Should().BeNull(
            "the aggregate assigns CurrentRevisionId only on subsequent-revision submission");
    }

    [Fact]
    public void CurrentRevision_StillResolvesToInitialRevisionWhenIdIsNull()
    {
        var test = TestData.Draft();

        test.Submittal.CurrentRevision.Should().NotBeNull();
        test.Submittal.CurrentRevision.RevisionNumber.Should().Be(1);
    }

    [Fact]
    public void DocumentsAddedToDraftRevision_AreRetrievableViaCurrentRevision()
    {
        var test = TestData.Draft();
        test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));

        test.Submittal.CurrentRevision.Documents.Should().HaveCount(1);
    }
}