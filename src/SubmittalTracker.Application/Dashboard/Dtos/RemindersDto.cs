using SubmittalTracker.Application.Submittals.Dtos;

namespace SubmittalTracker.Application.Dashboard.Dtos;

public sealed record RemindersDto
{
    // Submitter
    public IReadOnlyList<SubmittalListItemDto> RevisionRequiredForSubmitter { get; init; }
        = Array.Empty<SubmittalListItemDto>();
    public IReadOnlyList<SubmittalListItemDto> AwaitingAcknowledgementForSubmitter { get; init; }
        = Array.Empty<SubmittalListItemDto>();

    // ProjectManager
    public IReadOnlyList<SubmittalListItemDto> AwaitingReviewerAssignment { get; init; }
        = Array.Empty<SubmittalListItemDto>();
    public IReadOnlyList<SubmittalListItemDto> OverdueInMyProjects { get; init; }
        = Array.Empty<SubmittalListItemDto>();

    // TechnicalReviewer
    public IReadOnlyList<SubmittalListItemDto> AssignedToMe { get; init; }
        = Array.Empty<SubmittalListItemDto>();
    public IReadOnlyList<SubmittalListItemDto> OverdueAssignedToMe { get; init; }
        = Array.Empty<SubmittalListItemDto>();

    // SystemAdministrator
    public IReadOnlyList<SubmittalListItemDto> SystemWideOverdue { get; init; }
        = Array.Empty<SubmittalListItemDto>();
}