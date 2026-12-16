using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Dtos;

namespace SubmittalTracker.Tests.Application.Projects.Doubles;

/// <summary>
/// Query service fake. Tests seed memberships explicitly via
/// <see cref="SeedMembership"/> — the default state is "not a member," which
/// is what the authorization failure scenarios need.
/// </summary>
public sealed class FakeProjectQueryService : IProjectQueryService
{
    private readonly Dictionary<Guid, ProjectDetailsDto> _projects = new();
    private readonly HashSet<(Guid ProjectId, Guid UserId)> _memberships = new();

    public void Seed(ProjectDetailsDto project) => _projects[project.ProjectId] = project;

    public void SeedMembership(Guid projectId, Guid userId)
        => _memberships.Add((projectId, userId));

    public Task<PagedResult<ProjectListItemDto>> ListAsync(
        ProjectListFilter filter, int page, int pageSize, CancellationToken ct = default)
        => Task.FromResult(PagedResult<ProjectListItemDto>.Empty(page, pageSize));

    public Task<ProjectDetailsDto?> GetByIdAsync(Guid projectId, CancellationToken ct = default)
        => Task.FromResult(_projects.GetValueOrDefault(projectId));

    public Task<IReadOnlyList<ProjectMemberDto>> GetMembersAsync(Guid projectId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ProjectMemberDto>>(Array.Empty<ProjectMemberDto>());

    public Task<IReadOnlyList<ReviewerCandidateDto>> GetReviewerCandidatesAsync(
        Guid projectId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ReviewerCandidateDto>>(Array.Empty<ReviewerCandidateDto>());

    public Task<bool> IsMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default)
        => Task.FromResult(_memberships.Contains((projectId, userId)));
}