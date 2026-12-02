using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Infrastructure.Persistence.Context;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Companies.Repositories;

public sealed class CompanyRepository : ICompanyRepository
{
    private readonly SubmittalTrackerDbContext _context;
    public CompanyRepository(SubmittalTrackerDbContext context) => _context = context;

    public Task<ResponsibleCompany?> GetByIdAsync(Guid companyId, CancellationToken ct = default)
        => _context.ResponsibleCompanies.FirstOrDefaultAsync(c => c.Id == companyId, ct);

    public void Add(ResponsibleCompany company) => _context.ResponsibleCompanies.Add(company);
    public void Remove(ResponsibleCompany company) => _context.ResponsibleCompanies.Remove(company);
}