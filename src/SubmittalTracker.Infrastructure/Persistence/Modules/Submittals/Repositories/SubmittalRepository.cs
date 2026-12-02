using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Submittals.Repositories;

public sealed class SubmittalRepository : ISubmittalRepository
{
    private readonly SubmittalTrackerDbContext _context;

    public SubmittalRepository(SubmittalTrackerDbContext context) => _context = context;

    public async Task<Submittal?> GetByIdAsync(Guid submittalId, CancellationToken ct = default)
    {
        // Full aggregate graph — required for all domain operations (Application Design §2.2).
        // Split query avoids Cartesian explosion across the four collections.
        // StatusTransitions is internal on Submittal — string-based Include is the only option
        // and works because Infrastructure has InternalsVisibleTo access.
        return await _context.Submittals
            .AsSplitQuery()
            .Include(s => s.Revisions).ThenInclude(r => r.Documents)
            .Include(s => s.Revisions).ThenInclude(r => r.Review).ThenInclude(rv => rv!.Reassignments)
            .Include(s => s.Revisions).ThenInclude(r => r.Acknowledgement)
            .Include(s => s.Revisions).ThenInclude(r => r.ReturnByOverrides)
            .Include("StatusTransitions")
            .FirstOrDefaultAsync(s => s.Id == submittalId, ct);
    }

    public async Task<int> GetMaxSequenceAsync(
        Guid projectId, SpecSectionCode specSectionCode, CancellationToken ct = default)
    {
        // Returns 0 if no submittal exists yet for (project, spec section code).
        // The caller adds 1 to produce the next sequence.
        var max = await _context.Submittals
            .AsNoTracking()
            .Where(s => s.ProjectId == projectId
                && s.Number.SpecSectionCode.Code == specSectionCode.Code)
            .MaxAsync(s => (int?)s.Number.Sequence, ct);

        return max ?? 0;
    }

    public void Add(Submittal submittal) => _context.Submittals.Add(submittal);

    public void Remove(Submittal submittal) => _context.Submittals.Remove(submittal);
}