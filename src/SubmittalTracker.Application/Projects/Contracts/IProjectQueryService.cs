using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Dtos;

namespace SubmittalTracker.Application.Projects.Contracts;

public interface IProjectQueryService
{
    Task<PagedResult<ProjectListItemDto>> ListAsync(
        ProjectListFilter filter, int page, int pageSize, CancellationToken ct = default);

    Task<ProjectDetailsDto?> GetByIdAsync(Guid projectId, CancellationToken ct = default);

    Task<IReadOnlyList<ProjectMemberDto>> GetMembersAsync(Guid projectId, CancellationToken ct = default);

    Task<IReadOnlyList<ReviewerCandidateDto>> GetReviewerCandidatesAsync(Guid projectId, CancellationToken ct = default);

    Task<bool> IsMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
}