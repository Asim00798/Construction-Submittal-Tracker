using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Companies.Queries;

public sealed class CompanyQueryService : ICompanyQueryService
{
    private readonly SubmittalTrackerDbContext _context;
    public CompanyQueryService(SubmittalTrackerDbContext context) => _context = context;

    public async Task<PagedResult<CompanyListItemDto>> ListAsync(
        CompanyListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.ResponsibleCompanies.AsNoTracking().AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(c => c.Status == filter.Status.Value);
        if (filter.Type.HasValue)
            query = query.Where(c => c.Type == filter.Type.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = query.Where(c => c.Name.Contains(filter.SearchTerm));

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CompanyListItemDto
            {
                CompanyId = c.Id,
                Name = c.Name,
                Type = c.Type,
                Status = c.Status
            })
            .ToListAsync(ct);

        return new PagedResult<CompanyListItemDto>(items, page, pageSize, total);
    }

    public async Task<CompanyDetailsDto?> GetByIdAsync(Guid companyId, CancellationToken ct = default)
    {
        return await _context.ResponsibleCompanies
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
                ContactEmail = c.Contact != null && c.Contact.Email != null ? c.Contact.Email.Value : null,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<CompanyListItemDto>> GetActiveAsync(CancellationToken ct = default)
    {
        return await _context.ResponsibleCompanies
            .AsNoTracking()
            .Where(c => c.Status == CompanyStatus.Active)
            .OrderBy(c => c.Name)
            .Select(c => new CompanyListItemDto
            {
                CompanyId = c.Id,
                Name = c.Name,
                Type = c.Type,
                Status = c.Status
            })
            .ToListAsync(ct);
    }
}