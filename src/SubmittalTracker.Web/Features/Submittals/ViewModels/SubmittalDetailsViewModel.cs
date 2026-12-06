using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.ViewModels;

public sealed class SubmittalDetailsViewModel
{
    public Guid SubmittalId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string TypeLabel { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ClosedAt { get; init; }

    public string ProjectName { get; init; } = string.Empty;
    public string SpecSectionDisplay { get; init; } = string.Empty;
    public string CompanyName { get; init; } = string.Empty;
    public Guid ProjectId { get; init; }
    public Guid CurrentRevisionId { get; init; }

    public IReadOnlyList<SubmittalRevisionItemViewModel> Revisions { get; init; } = Array.Empty<SubmittalRevisionItemViewModel>();
    public IReadOnlyList<SubmittalAuditItemViewModel> AuditTrail { get; init; } = Array.Empty<SubmittalAuditItemViewModel>();

    public SubmittalActionFlags Actions { get; init; } = new();
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();
}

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

    public IReadOnlyList<(Guid DocumentId, Guid FileId, DateTimeOffset UploadedAt)> Documents { get; init; }
        = Array.Empty<(Guid, Guid, DateTimeOffset)>();
}

public sealed class SubmittalAuditItemViewModel
{
    public Guid TransitionId { get; init; }
    public string FromStatusLabel { get; init; } = string.Empty;
    public string ToStatusLabel { get; init; } = string.Empty;
    public DateTimeOffset ChangedAt { get; init; }
    public string? Reason { get; init; }
}

public sealed class SubmittalActionFlags
{
    // Draft lifecycle (Submitter)
    public bool CanAddDocument { get; init; }
    public bool CanRemoveDocument { get; init; }
    public bool CanSubmitInitial { get; init; }
    public bool CanWithdraw { get; init; }

    // Deadline management (PM)
    public bool CanSetPlannedReturnByDate { get; init; }
    public bool CanOverrideReturnByDate { get; init; }

    // Review cycle (PM + Reviewer + Submitter)
    public bool CanAssignReviewer { get; init; }
    public bool CanReassignReviewer { get; init; }
    public bool CanRecordDecision { get; init; }
    public bool CanAcknowledge { get; init; }

    // Revision cycle (Submitter)
    public bool CanSubmitNewRevision { get; init; }
    public bool CanAbandon { get; init; }
}