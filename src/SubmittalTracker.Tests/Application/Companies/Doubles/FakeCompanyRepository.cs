using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Domain.Companies.Entities;

namespace SubmittalTracker.Tests.Application.Companies.Doubles;

public sealed class FakeCompanyRepository : ICompanyRepository
{
    private readonly Dictionary<Guid, ResponsibleCompany> _companies = new();

    public void Seed(ResponsibleCompany company) => _companies[company.Id] = company;

    public Task<ResponsibleCompany?> GetByIdAsync(Guid companyId, CancellationToken ct = default)
        => Task.FromResult(_companies.GetValueOrDefault(companyId));

    public void Add(ResponsibleCompany company) => _companies[company.Id] = company;

    public void Remove(ResponsibleCompany company) => _companies.Remove(company.Id);
}