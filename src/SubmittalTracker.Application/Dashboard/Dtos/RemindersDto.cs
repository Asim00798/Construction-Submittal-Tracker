using SubmittalTracker.Application.Submittals.Dtos;

namespace SubmittalTracker.Application.Dashboard.Dtos;

public sealed record RemindersDto
{
    public IReadOnlyList<SubmittalListItemDto> SubmittalsAwaitingReviewerAssignment { get; init; }
        = Array.Empty<SubmittalListItemDto>();

    public IReadOnlyList<SubmittalListItemDto> SubmittalsAwaitingAcknowledgement { get; init; }
        = Array.Empty<SubmittalListItemDto>();

    public IReadOnlyList<SubmittalListItemDto> OverdueReviews { get; init; }
        = Array.Empty<SubmittalListItemDto>();

    public IReadOnlyList<SubmittalListItemDto> ApproachingReviews { get; init; }
        = Array.Empty<SubmittalListItemDto>();
}