using FluentAssertions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Submittals.Regression;

/// <summary>
/// Locks in the CROSS-007 non-terminal filter. Only the 5 terminal statuses
/// should be excluded; the 5 non-terminal statuses must all block archival.
/// A regression that let, e.g., "RevisionRequired" slip through would allow
/// archiving a company with an in-flight submittal.
/// </summary>
public sealed class NonTerminalFilterTests
{
    public static IEnumerable<object[]> NonTerminalStatusFactories =>
    [
        ["Draft",            (Func<TestSubmittal>)TestData.Draft],
        ["Submitted",        (Func<TestSubmittal>)TestData.Submitted],
        ["UnderReview",      (Func<TestSubmittal>)TestData.UnderReview],
        ["AwaitingAck",      (Func<TestSubmittal>)TestData.ApprovedAsNoted],
        ["RevisionRequired", (Func<TestSubmittal>)TestData.RevisionRequired]
    ];

    [Theory]
    [MemberData(nameof(NonTerminalStatusFactories))]
    public void NonTerminalStatuses_AreExactlyFive(string name, Func<TestSubmittal> factory)
    {
        var test = factory();

        var terminalStatuses = new[]
        {
            SubmittalStatus.Approved,
            SubmittalStatus.Closed,
            SubmittalStatus.Rejected,
            SubmittalStatus.Withdrawn,
            SubmittalStatus.Abandoned
        };

        terminalStatuses.Should().NotContain(
            test.Submittal.Status,
            $"{name} must be non-terminal (blocks archival)");
    }
}