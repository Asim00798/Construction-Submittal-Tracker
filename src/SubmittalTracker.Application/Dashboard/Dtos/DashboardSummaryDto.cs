using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Dashboard.Dtos;

public sealed record DashboardSummaryDto
{
    public Guid CurrentUserId { get; init; }
    public UserRole CurrentRole { get; init; }

    // Submitter
    public int DraftCount { get; init; }
    public int RevisionRequiredCount { get; init; }
    public int AwaitingAcknowledgementCount { get; init; }

    // ProjectManager
    public int AwaitingReviewerAssignmentCount { get; init; }
    public int UnderReviewInMyProjectsCount { get; init; }
    public int OverdueInMyProjectsCount { get; init; }

    // TechnicalReviewer
    public int AssignedToMeCount { get; init; }
    public int OverdueAssignedToMeCount { get; init; }

    // SystemAdministrator
    public int TotalUsersCount { get; init; }
    public int TotalActiveProjectsCount { get; init; }
    public int TotalActiveSubmittalsCount { get; init; }
    public int TotalSystemOverdueCount { get; init; }
}