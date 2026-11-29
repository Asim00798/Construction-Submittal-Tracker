using SubmittalTracker.Domain.Projects.Entities;

namespace SubmittalTracker.Application.Projects.Contracts;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid projectId, CancellationToken ct = default);
    void Add(Project project);
    void Remove(Project project);
}