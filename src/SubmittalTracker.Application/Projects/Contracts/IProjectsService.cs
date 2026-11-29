using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Dtos;

namespace SubmittalTracker.Application.Projects.Contracts;

public interface IProjectsService
{
    // Writes
    Task<CreateProjectResult> CreateProjectAsync(CreateProjectRequest request, CancellationToken ct = default);
    Task ChangeReviewPeriodAsync(Guid projectId, int newDays, CancellationToken ct = default);
    Task ArchiveAsync(Guid projectId, CancellationToken ct = default);
    Task ReactivateAsync(Guid projectId, CancellationToken ct = default);
    Task SelectSpecSectionAsync(Guid projectId, Guid specSectionId, CancellationToken ct = default);
    Task DeselectSpecSectionAsync(Guid projectId, Guid specSectionId, CancellationToken ct = default);
    Task AddMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
    Task RemoveMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
}