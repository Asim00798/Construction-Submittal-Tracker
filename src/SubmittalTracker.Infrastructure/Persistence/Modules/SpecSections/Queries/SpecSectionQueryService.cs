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

    public async Task<SpecSectionDetailsDto?> GetByIdAsync(Guid specSectionId, CancellationToken ct = default)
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

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetActiveAsync(CancellationToken ct = default)
    {
        return await _context.SpecSections
            .AsNoTracking()
            .Where(s => s.Status == SpecSectionStatus.Active)
            .OrderBy(s => s.Code)                              
            .Select(s => new SpecSectionListItemDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetForProjectAsync(
        Guid projectId, CancellationToken ct = default)
    {
        return await _context.Set<Domain.Projects.Entities.ProjectSpecSection>()
            .AsNoTracking()
            .Where(ps => ps.ProjectId == projectId)
            .Join(_context.SpecSections, ps => ps.SpecSectionId, s => s.Id, (ps, s) => new SpecSectionListItemDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status
            })
            .OrderBy(s => s.Code)
            .ToListAsync(ct);
    }
}