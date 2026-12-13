using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.SpecSections.Queries;

public sealed class SpecSectionQueryService : ISpecSectionQueryService
{
    private readonly SubmittalTrackerDbContext _context;

    public SpecSectionQueryService(SubmittalTrackerDbContext context) => _context = context;

    // ══════════════════════════════════════════════════════════════
    // ListAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<PagedResult<SpecSectionListItemDto>> ListAsync(
        SpecSectionListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(filter);
        var total = await query.CountAsync(ct);
        var items = await ProjectPageAsync(query, page, pageSize, ct);

        return new PagedResult<SpecSectionListItemDto>(items, page, pageSize, total);
    }

    /// <summary>
    /// Applies the optional Status and SearchTerm filters to the spec-section query.
    /// </summary>
    private IQueryable<SpecSection> BuildFilteredQuery(SpecSectionListFilter filter)
    {
        var query = _context.SpecSections.AsNoTracking();

        if (filter.Status.HasValue)
            query = query.Where(s => s.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = ApplySearchFilter(query, filter.SearchTerm);

        return query;
    }

    /// <summary>
    /// Free-text search across Title and Code. Code is matched via
    /// <see cref="EF.Property{TProperty}"/> because the <c>Code</c> property on the
    /// entity is a value object (<c>SpecSectionCode</c>) — EF Core cannot translate
    /// <c>Contains</c> directly on the value-object property.
    /// </summary>
    private static IQueryable<SpecSection> ApplySearchFilter(
        IQueryable<SpecSection> query, string term)
    {
        return query.Where(s =>
            s.Title.Contains(term)
            || EF.Property<string>(s, "Code").Contains(term));
    }

    /// <summary>
    /// Applies code-ordering, pagination, and the list-item projection to a filtered query.
    /// </summary>
    private static Task<List<SpecSectionListItemDto>> ProjectPageAsync(
        IQueryable<SpecSection> query, int page, int pageSize, CancellationToken ct)
    {
        return OrderByCode(query)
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
    }

    // ══════════════════════════════════════════════════════════════
    // GetByIdAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<SpecSectionDetailsDto?> GetByIdAsync(
        Guid specSectionId, CancellationToken ct = default)
    {
        return await BuildDetailsQuery(specSectionId).FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Builds the details projection for a single spec section.
    /// </summary>
    private IQueryable<SpecSectionDetailsDto> BuildDetailsQuery(Guid specSectionId)
    {
        return _context.SpecSections
            .AsNoTracking()
            .Where(s => s.Id == specSectionId)
            .Select(s => new SpecSectionDetailsDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status,
                CreatedAt = s.CreatedAt
            });
    }

    // ══════════════════════════════════════════════════════════════
    // GetActiveAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetActiveAsync(
        CancellationToken ct = default)
    {
        return await BuildActiveQuery().ToListAsync(ct);
    }

    /// <summary>
    /// Builds the active-spec-sections projection, ordered by code.
    /// </summary>
    private IQueryable<SpecSectionListItemDto> BuildActiveQuery()
    {
        return OrderByCode(_context.SpecSections
                .AsNoTracking()
                .Where(s => s.Status == SpecSectionStatus.Active))
            .Select(s => new SpecSectionListItemDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status
            });
    }

    // ══════════════════════════════════════════════════════════════
    // GetForProjectAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetForProjectAsync(
        Guid projectId, CancellationToken ct = default)
    {
        var specSectionIds = await LoadProjectSpecSectionIdsAsync(projectId, ct);
        if (specSectionIds.Count == 0)
            return Array.Empty<SpecSectionListItemDto>();

        return await LoadSpecSectionsByIdsAsync(specSectionIds, ct);
    }

    /// <summary>
    /// Step 1 of <see cref="GetForProjectAsync"/> — loads the spec-section IDs
    /// selected for the project. One column, one table, no projection ambiguity.
    /// </summary>
    private async Task<List<Guid>> LoadProjectSpecSectionIdsAsync(
        Guid projectId, CancellationToken ct)
    {
        return await _context.Set<Domain.Projects.Entities.ProjectSpecSection>()
            .AsNoTracking()
            .Where(ps => ps.ProjectId == projectId)
            .Select(ps => ps.SpecSectionId)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Step 2 of <see cref="GetForProjectAsync"/> — loads the full list items for
    /// the resolved spec-section IDs.
    /// <para>
    /// Two-step fetch avoids a Join + OrderBy on a projected DTO: EF Core cannot
    /// translate <c>OrderBy</c> on a value-object property after a Join reshapes
    /// the query with a TransparentIdentifier.
    /// </para>
    /// </summary>
    private async Task<IReadOnlyList<SpecSectionListItemDto>> LoadSpecSectionsByIdsAsync(
        IReadOnlyList<Guid> specSectionIds, CancellationToken ct)
    {
        return await OrderByCode(_context.SpecSections
                .AsNoTracking()
                .Where(s => specSectionIds.Contains(s.Id)))
            .Select(s => new SpecSectionListItemDto
            {
                SpecSectionId = s.Id,
                Code = s.Code.Code,
                Title = s.Title,
                Status = s.Status
            })
            .ToListAsync(ct);
    }

    // ══════════════════════════════════════════════════════════════
    // Shared helpers
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Orders a spec-section query by the underlying Code column. Uses
    /// <see cref="EF.Property{TProperty}"/> because ordering directly on the value
    /// object property (<c>OrderBy(s => s.Code)</c>) is not translatable by EF Core
    /// when combined with a DTO projection in some EF versions.
    /// </summary>
    private static IQueryable<SpecSection> OrderByCode(IQueryable<SpecSection> query)
        => query.OrderBy(s => EF.Property<string>(s, "Code"));
}