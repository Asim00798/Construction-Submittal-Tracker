using SubmittalTracker.Application.Dashboard.Dtos;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Dashboard.ViewModels.ReminderList;

namespace SubmittalTracker.Web.Features.Dashboard.ViewModels.Index;

public sealed class DashboardIndexViewModel
{
    public Guid CurrentUserId { get; init; }
    public UserRole CurrentRole { get; init; }
    public string RoleLabel { get; init; } = string.Empty;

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

    // Reminder lists
    public IReadOnlyList<ReminderItemViewModel> RevisionRequiredItems { get; init; }
        = Array.Empty<ReminderItemViewModel>();
    public IReadOnlyList<ReminderItemViewModel> AwaitingAcknowledgementItems { get; init; }
        = Array.Empty<ReminderItemViewModel>();
    public IReadOnlyList<ReminderItemViewModel> AwaitingReviewerAssignmentItems { get; init; }
        = Array.Empty<ReminderItemViewModel>();
    public IReadOnlyList<ReminderItemViewModel> OverdueInMyProjectsItems { get; init; }
        = Array.Empty<ReminderItemViewModel>();
    public IReadOnlyList<ReminderItemViewModel> AssignedToMeItems { get; init; }
        = Array.Empty<ReminderItemViewModel>();
    public IReadOnlyList<ReminderItemViewModel> OverdueAssignedToMeItems { get; init; }
        = Array.Empty<ReminderItemViewModel>();
    public IReadOnlyList<ReminderItemViewModel> SystemWideOverdueItems { get; init; }
        = Array.Empty<ReminderItemViewModel>();

    public static DashboardIndexViewModel Build(DashboardSummaryDto summary, RemindersDto reminders) => new()
    {
        CurrentUserId = summary.CurrentUserId,
        CurrentRole = summary.CurrentRole,
        RoleLabel = FormatRole(summary.CurrentRole),
        DraftCount = summary.DraftCount,
        RevisionRequiredCount = summary.RevisionRequiredCount,
        AwaitingAcknowledgementCount = summary.AwaitingAcknowledgementCount,
        AwaitingReviewerAssignmentCount = summary.AwaitingReviewerAssignmentCount,
        UnderReviewInMyProjectsCount = summary.UnderReviewInMyProjectsCount,
        OverdueInMyProjectsCount = summary.OverdueInMyProjectsCount,
        AssignedToMeCount = summary.AssignedToMeCount,
        OverdueAssignedToMeCount = summary.OverdueAssignedToMeCount,
        TotalUsersCount = summary.TotalUsersCount,
        TotalActiveProjectsCount = summary.TotalActiveProjectsCount,
        TotalActiveSubmittalsCount = summary.TotalActiveSubmittalsCount,
        TotalSystemOverdueCount = summary.TotalSystemOverdueCount,
        RevisionRequiredItems = Map(reminders.RevisionRequiredForSubmitter),
        AwaitingAcknowledgementItems = Map(reminders.AwaitingAcknowledgementForSubmitter),
        AwaitingReviewerAssignmentItems = Map(reminders.AwaitingReviewerAssignment),
        OverdueInMyProjectsItems = Map(reminders.OverdueInMyProjects),
        AssignedToMeItems = Map(reminders.AssignedToMe),
        OverdueAssignedToMeItems = Map(reminders.OverdueAssignedToMe),
        SystemWideOverdueItems = Map(reminders.SystemWideOverdue)
    };

    private static IReadOnlyList<ReminderItemViewModel> Map(IReadOnlyList<SubmittalListItemDto> items) =>
        items.Select(i => new ReminderItemViewModel
        {
            SubmittalId = i.SubmittalId,
            Number = i.Number,
            Title = i.Title,
            StatusLabel = FormatStatus(i.Status)
        }).ToList();

    private static string FormatRole(UserRole role) => role switch
    {
        UserRole.Submitter => "Submitter",
        UserRole.ProjectManager => "Project Manager",
        UserRole.TechnicalReviewer => "Technical Reviewer",
        UserRole.SystemAdministrator => "System Administrator",
        _ => role.ToString()
    };

    private static string FormatStatus(SubmittalStatus status) => status switch
    {
        SubmittalStatus.UnderReview => "Under Review",
        SubmittalStatus.AwaitingAcknowledgement => "Awaiting Acknowledgement",
        SubmittalStatus.RevisionRequired => "Revision Required",
        _ => status.ToString()
    };
}