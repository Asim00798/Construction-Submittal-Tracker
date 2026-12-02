using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.SpecSections.Repositories;

public sealed class SpecSectionRepository : ISpecSectionRepository
{
    private readonly SubmittalTrackerDbContext _context;
    public SpecSectionRepository(SubmittalTrackerDbContext context) => _context = context;

    public Task<SpecSection?> GetByIdAsync(Guid specSectionId, CancellationToken ct = default)
        => _context.SpecSections.FirstOrDefaultAsync(s => s.Id == specSectionId, ct);

    public void Add(SpecSection specSection) => _context.SpecSections.Add(specSection);
    public void Remove(SpecSection specSection) => _context.SpecSections.Remove(specSection);
}