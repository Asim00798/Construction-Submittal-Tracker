using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Submittals.Details.ViewModels;

public sealed class SubmittalRevisionItemViewModel
{
    public Guid RevisionId { get; init; }
    public int RevisionNumber { get; init; }
    public bool IsCurrent { get; init; }

    public DateTimeOffset? SubmittedAt { get; init; }
    public string? SubmittedByName { get; init; }
    public DateOnly? ReturnByDate { get; init; }
    public DateOnly? PlannedReturnByDate { get; init; }
    public bool IsOverdue { get; init; }

    public string? ReviewerName { get; init; }
    public ReviewDecision? Decision { get; init; }
    public StatusBadgeViewModel DecisionBadge { get; init; } = null!;
    public string? Comments { get; init; }
    public DateTimeOffset? DecidedAt { get; init; }
    public DateTimeOffset? AcknowledgedAt { get; init; }

    /// <summary>
    /// Document references for this revision. Uses <see cref="SubmittalDocumentRefDto"/>
    /// (not a tuple) so the type flows cleanly from the query projection through to the
    /// view — EF Core cannot translate tuple literals in a projection that runs against
    /// the database.
    /// </summary>
    public IReadOnlyList<SubmittalDocumentRefDto> Documents { get; init; }
        = Array.Empty<SubmittalDocumentRefDto>();
}