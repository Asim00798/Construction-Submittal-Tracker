using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Projects.Repositories;

public sealed class ProjectRepository : IProjectRepository
{
    private readonly SubmittalTrackerDbContext _context;
    public ProjectRepository(SubmittalTrackerDbContext context) => _context = context;

    public async Task<Project?> GetByIdAsync(Guid projectId, CancellationToken ct = default)
    {
        // Split query: two collection navigations (SpecSections, Memberships) loaded
        // via Include would otherwise produce a Cartesian product (N × M rows per
        // project) and trigger EF's MultipleCollectionIncludeWarning. AsSplitQuery
        // issues one query per collection instead. Same pattern as
        // SubmittalRepository.GetByIdAsync.
        return await _context.Projects
            .AsSplitQuery()
            .Include(p => p.SpecSections)
            .Include(p => p.Memberships)
            .FirstOrDefaultAsync(p => p.Id == projectId, ct);
    }

    public void Add(Project project) => _context.Projects.Add(project);
    public void Remove(Project project) => _context.Projects.Remove(project);
}