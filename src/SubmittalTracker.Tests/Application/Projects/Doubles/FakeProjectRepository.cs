using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Domain.Projects.Entities;

namespace SubmittalTracker.Tests.Application.Projects.Doubles;

public sealed class FakeProjectRepository : IProjectRepository
{
    private readonly Dictionary<Guid, Project> _projects = new();

    public void Seed(Project project) => _projects[project.Id] = project;

    public Task<Project?> GetByIdAsync(Guid projectId, CancellationToken ct = default)
        => Task.FromResult(_projects.GetValueOrDefault(projectId));

    public void Add(Project project) => _projects[project.Id] = project;

    public void Remove(Project project) => _projects.Remove(project.Id);
}