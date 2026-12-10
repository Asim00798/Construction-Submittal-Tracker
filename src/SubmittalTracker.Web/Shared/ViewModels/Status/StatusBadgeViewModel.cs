using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Web.Shared.ViewModels.Status;

public sealed class StatusBadgeViewModel
{
    public string Label { get; init; } = string.Empty;
    public string CssClass { get; init; } = string.Empty;

    public static StatusBadgeViewModel From(CompanyStatus status) => status switch
    {
        CompanyStatus.Active => new() { Label = "Active", CssClass = "bg-success" },
        CompanyStatus.Archived => new() { Label = "Archived", CssClass = "bg-secondary" },
        _ => new() { Label = status.ToString(), CssClass = "bg-secondary" }
    };

    public static StatusBadgeViewModel From(SpecSectionStatus status) => status switch
    {
        SpecSectionStatus.Active => new() { Label = "Active", CssClass = "bg-success" },
        SpecSectionStatus.Archived => new() { Label = "Archived", CssClass = "bg-secondary" },
        _ => new() { Label = status.ToString(), CssClass = "bg-secondary" }
    };

    public static StatusBadgeViewModel From(ProjectStatus status) => status switch
    {
        ProjectStatus.Active => new() { Label = "Active", CssClass = "bg-success" },
        ProjectStatus.Archived => new() { Label = "Archived", CssClass = "bg-secondary" },
        _ => new() { Label = status.ToString(), CssClass = "bg-secondary" }
    };

    public static StatusBadgeViewModel From(UserStatus status) => status switch
    {
        UserStatus.Active => new() { Label = "Active", CssClass = "bg-success" },
        UserStatus.Deactivated => new() { Label = "Deactivated", CssClass = "bg-secondary" },
        _ => new() { Label = status.ToString(), CssClass = "bg-secondary" }
    };

    public static StatusBadgeViewModel From(SubmittalStatus status) => status switch
    {
        SubmittalStatus.Draft => new() { Label = "Draft", CssClass = "bg-secondary" },
        SubmittalStatus.Submitted => new() { Label = "Submitted", CssClass = "bg-info text-dark" },
        SubmittalStatus.UnderReview => new() { Label = "Under review", CssClass = "bg-primary" },
        SubmittalStatus.Approved => new() { Label = "Approved", CssClass = "bg-success" },
        SubmittalStatus.AwaitingAcknowledgement => new() { Label = "Awaiting acknowledgement", CssClass = "bg-warning text-dark" },
        SubmittalStatus.Closed => new() { Label = "Closed", CssClass = "bg-success" },
        SubmittalStatus.RevisionRequired => new() { Label = "Revision required", CssClass = "bg-warning text-dark" },
        SubmittalStatus.Rejected => new() { Label = "Rejected", CssClass = "bg-danger" },
        SubmittalStatus.Withdrawn => new() { Label = "Withdrawn", CssClass = "bg-secondary" },
        SubmittalStatus.Abandoned => new() { Label = "Abandoned", CssClass = "bg-secondary" },
        _ => new() { Label = status.ToString(), CssClass = "bg-secondary" }
    };

    public static StatusBadgeViewModel From(ReviewDecision? decision) => decision switch
    {
        null => new() { Label = "Pending", CssClass = "bg-secondary" },
        ReviewDecision.Approved => new() { Label = "Approved", CssClass = "bg-success" },
        ReviewDecision.ApprovedAsNoted => new() { Label = "Approved as noted", CssClass = "bg-warning text-dark" },
        ReviewDecision.ReviseAndResubmit => new() { Label = "Revise and resubmit", CssClass = "bg-warning text-dark" },
        ReviewDecision.Rejected => new() { Label = "Rejected", CssClass = "bg-danger" },
        _ => new() { Label = decision.ToString()!, CssClass = "bg-secondary" }
    };
}