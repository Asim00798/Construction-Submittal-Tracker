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
        // AsSplitQuery avoids Cartesian explosion across the four collections.
        // StatusTransitions is internal on Submittal; the strongly-typed Include compiles
        // in Infrastructure because the Domain assembly carries
        // [InternalsVisibleTo("SubmittalTracker.Infrastructure")].
        return await _context.Submittals
            .AsSplitQuery()
            .Include(s => s.Revisions).ThenInclude(r => r.Documents)
            .Include(s => s.Revisions).ThenInclude(r => r.Review).ThenInclude(rv => rv!.Reassignments)
            .Include(s => s.Revisions).ThenInclude(r => r.Acknowledgement)
            .Include(s => s.Revisions).ThenInclude(r => r.ReturnByOverrides)
            .Include(s => s.StatusTransitions)
            .FirstOrDefaultAsync(s => s.Id == submittalId, ct);
    }

    public async Task<int> GetMaxSequenceAsync(
        Guid projectId, SpecSectionCode specSectionCode, CancellationToken ct = default)
    {
        // Returns 0 if no submittal exists yet for (project, spec section code).
        // The caller adds 1 to produce the next sequence.
        //
        // EF Core cannot translate `s.Number.SpecSectionCode.Code == specSectionCode.Code`
        // inside a WHERE predicate — navigating the `.Code` property of a value object is
        // only supported in projections (where the conversion runs client-side during
        // materialisation). Comparing the value objects directly lets EF apply the
        // configured HasConversion to both sides, producing a simple string equality
        // against the NumberSpecSectionCode column.
        var max = await _context.Submittals
            .AsNoTracking()
            .Where(s => s.ProjectId == projectId
                && s.Number.SpecSectionCode == specSectionCode)
            .MaxAsync(s => (int?)s.Number.Sequence, ct);

        return max ?? 0;
    }

    public void Add(Submittal submittal) => _context.Submittals.Add(submittal);

    public void Remove(Submittal submittal) => _context.Submittals.Remove(submittal);
}