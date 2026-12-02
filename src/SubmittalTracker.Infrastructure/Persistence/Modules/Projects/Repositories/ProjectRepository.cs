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
        return await _context.Projects
            .Include(p => p.SpecSections)
            .Include(p => p.Memberships)
            .FirstOrDefaultAsync(p => p.Id == projectId, ct);
    }

    public void Add(Project project) => _context.Projects.Add(project);
    public void Remove(Project project) => _context.Projects.Remove(project);
}