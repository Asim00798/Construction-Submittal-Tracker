using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Contracts;

public interface ISubmittalsService
{
    // Write — draft phase
    Task<CreateSubmittalResult> CreateSubmittalAsync(CreateSubmittalRequest request, CancellationToken ct = default);
    Task<Guid> AddDraftDocumentAsync(Guid submittalId, Stream content, string fileName, string contentType, string? description, CancellationToken ct = default);
    Task RemoveDraftDocumentAsync(Guid submittalId, Guid documentId, CancellationToken ct = default);

    // Write — submission
    Task<SubmitRevisionResult> SubmitInitialRevisionAsync(Guid submittalId, CancellationToken ct = default);
    Task<SubmitRevisionResult> SubmitNewRevisionAsync(Guid submittalId, IReadOnlyList<DocumentUpload> documents, CancellationToken ct = default);

    // Write — review workflow
    Task AssignReviewerAsync(Guid submittalId, Guid reviewerUserId, CancellationToken ct = default);
    Task ReassignReviewerAsync(Guid submittalId, Guid newReviewerUserId, string? reason, CancellationToken ct = default);
    Task RecordDecisionAsync(Guid submittalId, ReviewDecision decision, string? comments, CancellationToken ct = default);
    Task AcknowledgeAsync(Guid submittalId, string? comments, CancellationToken ct = default);

    // Write — Return-By management
    Task SetPlannedReturnByDateAsync(Guid submittalId, DateOnly plannedDate, CancellationToken ct = default);
    Task OverrideReturnByDateAsync(Guid submittalId, DateOnly newDate, string? reason, CancellationToken ct = default);

    // Write — voluntary termination
    Task WithdrawAsync(Guid submittalId, string reason, CancellationToken ct = default);
    Task AbandonAsync(Guid submittalId, string reason, CancellationToken ct = default);
}