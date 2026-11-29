using SubmittalTracker.Domain.Companies.Entities;

namespace SubmittalTracker.Application.Companies.Contracts;

public interface ICompanyRepository
{
    Task<ResponsibleCompany?> GetByIdAsync(Guid companyId, CancellationToken ct = default);
    void Add(ResponsibleCompany company);
    void Remove(ResponsibleCompany company);
}