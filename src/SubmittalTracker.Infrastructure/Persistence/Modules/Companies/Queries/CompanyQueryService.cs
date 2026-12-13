using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Companies.Queries;

public sealed class CompanyQueryService : ICompanyQueryService
{
    private readonly SubmittalTrackerDbContext _context;

    public CompanyQueryService(SubmittalTrackerDbContext context) => _context = context;

    // ══════════════════════════════════════════════════════════════
    // ListAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<PagedResult<CompanyListItemDto>> ListAsync(
        CompanyListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(filter);
        var total = await query.CountAsync(ct);
        var items = await ProjectPageAsync(query, page, pageSize, ct);

        return new PagedResult<CompanyListItemDto>(items, page, pageSize, total);
    }

    /// <summary>
    /// Applies the optional Status, Type, and SearchTerm filters to the
    /// responsible-company query.
    /// </summary>
    private IQueryable<ResponsibleCompany> BuildFilteredQuery(CompanyListFilter filter)
    {
        var query = _context.ResponsibleCompanies.AsNoTracking();

        if (filter.Status.HasValue)
            query = ApplyStatusFilter(query, filter.Status.Value);
        if (filter.Type.HasValue)
            query = ApplyTypeFilter(query, filter.Type.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = ApplySearchFilter(query, filter.SearchTerm);

        return query;
    }

    /// <summary>Scopes the query to companies with the given status.</summary>
    private static IQueryable<ResponsibleCompany> ApplyStatusFilter(
        IQueryable<ResponsibleCompany> query, CompanyStatus status)
    {
        return query.Where(c => c.Status == status);
    }

    /// <summary>Scopes the query to companies with the given type.</summary>
    private static IQueryable<ResponsibleCompany> ApplyTypeFilter(
        IQueryable<ResponsibleCompany> query, CompanyType type)
    {
        return query.Where(c => c.Type == type);
    }

    /// <summary>Free-text search across company Name.</summary>
    private static IQueryable<ResponsibleCompany> ApplySearchFilter(
        IQueryable<ResponsibleCompany> query, string term)
    {
        return query.Where(c => c.Name.Contains(term));
    }

    /// <summary>
    /// Applies name-ordering, pagination, and the list-item projection to a
    /// filtered query.
    /// </summary>
    private static Task<List<CompanyListItemDto>> ProjectPageAsync(
        IQueryable<ResponsibleCompany> query, int page, int pageSize, CancellationToken ct)
    {
        return query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => ProjectListItem(c))
            .ToListAsync(ct);
    }

    // ══════════════════════════════════════════════════════════════
    // GetByIdAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<CompanyDetailsDto?> GetByIdAsync(Guid companyId, CancellationToken ct = default)
    {
        return await BuildDetailsQuery(companyId).FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Builds the details projection for a single responsible company, including
    /// its optional contact fields (flattened from the <c>CompanyContact</c> value
    /// object — null when the company has no contact information).
    /// </summary>
    private IQueryable<CompanyDetailsDto> BuildDetailsQuery(Guid companyId)
    {
        return _context.ResponsibleCompanies
            .AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => new CompanyDetailsDto
            {
                CompanyId = c.Id,
                Name = c.Name,
                Type = c.Type,
                Status = c.Status,
                ContactName = c.Contact != null ? c.Contact.Name : null,
                ContactPhone = c.Contact != null ? c.Contact.PhoneNumber : null,
                ContactEmail = c.Contact != null && c.Contact.Email != null
                    ? c.Contact.Email.Value
                    : null,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt
            });
    }

    // ══════════════════════════════════════════════════════════════
    // GetActiveAsync
    // ══════════════════════════════════════════════════════════════

    public async Task<IReadOnlyList<CompanyListItemDto>> GetActiveAsync(CancellationToken ct = default)
    {
        return await BuildActiveQuery().ToListAsync(ct);
    }

    /// <summary>
    /// Builds the active-companies projection, ordered by name.
    /// </summary>
    private IQueryable<CompanyListItemDto> BuildActiveQuery()
    {
        return _context.ResponsibleCompanies
            .AsNoTracking()
            .Where(c => c.Status == CompanyStatus.Active)
            .OrderBy(c => c.Name)
            .Select(c => ProjectListItem(c));
    }

    // ══════════════════════════════════════════════════════════════
    // Shared helpers
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Shared list-item projection used by both the paged list and the active-only
    /// dropdown queries. Ensures both surface the same subset of company fields.
    /// </summary>
    private static CompanyListItemDto ProjectListItem(ResponsibleCompany c) => new()
    {
        CompanyId = c.Id,
        Name = c.Name,
        Type = c.Type,
        Status = c.Status
    };
}