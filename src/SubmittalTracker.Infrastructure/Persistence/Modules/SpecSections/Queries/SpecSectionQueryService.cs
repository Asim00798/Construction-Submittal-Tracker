using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.SpecSections.Queries;

public sealed class SpecSectionQueryService : ISpecSectionQueryService
{
    private readonly SubmittalTrackerDbContext _context;

    public SpecSectionQueryService(SubmittalTrackerDbContext context) => _context = context;

    // ── List ────────────────────────────────────────────────────────

    public async Task<PagedResult<SpecSectionListItemDto>> ListAsync(
        SpecSectionListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.SpecSections.AsNoTracking().AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(s => s.Status == filter.Status.Value);

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm;
            query = query.Where(s =>
                s.Title.Contains(term)
                || EF.Property<string>(s, "Code").Contains(term));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(s => EF.Property<string>(s, "Code"))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SpecSectionListItemDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status
            })
            .ToListAsync(ct);

        return new PagedResult<SpecSectionListItemDto>(items, page, pageSize, total);
    }

    // ── Details ─────────────────────────────────────────────────────

    public async Task<SpecSectionDetailsDto?> GetByIdAsync(
        Guid specSectionId, CancellationToken ct = default)
    {
        return await _context.SpecSections
            .AsNoTracking()
            .Where(s => s.Id == specSectionId)
            .Select(s => new SpecSectionDetailsDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status,
                CreatedAt = s.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
    }

    // ── Active ──────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetActiveAsync(
        CancellationToken ct = default)
    {
        // Order by the underlying column via EF.Property — ordering by the value
        // object directly (`OrderBy(s => s.Code)`) is not translatable by EF Core
        // when combined with projection to a DTO in some EF versions.
        return await _context.SpecSections
            .AsNoTracking()
            .Where(s => s.Status == SpecSectionStatus.Active)
            .OrderBy(s => EF.Property<string>(s, "Code"))
            .Select(s => new SpecSectionListItemDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status
            })
            .ToListAsync(ct);
    }

    // ── For project ─────────────────────────────────────────────────

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetForProjectAsync(
        Guid projectId, CancellationToken ct = default)
    {
        // Two-step fetch to avoid a Join + OrderBy on a projected DTO — EF Core
        // cannot translate `OrderBy` on a value-object property (`SpecSectionCode.Code`)
        // after a Join reshapes the query with a TransparentIdentifier.
        //
        // Step 1: the selected spec-section IDs for this project (one column, one table).
        var specSectionIds = await _context.Set<Domain.Projects.Entities.ProjectSpecSection>()
            .AsNoTracking()
            .Where(ps => ps.ProjectId == projectId)
            .Select(ps => ps.SpecSectionId)
            .ToListAsync(ct);

        if (specSectionIds.Count == 0)
            return Array.Empty<SpecSectionListItemDto>();

        // Step 2: the spec sections themselves, ordered by the underlying Code
        // column via EF.Property — same pattern as ListAsync and GetActiveAsync.
        return await _context.SpecSections
            .AsNoTracking()
            .Where(s => specSectionIds.Contains(s.Id))
            .OrderBy(s => EF.Property<string>(s, "Code"))
            .Select(s => new SpecSectionListItemDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status
            })
            .ToListAsync(ct);
    }
}