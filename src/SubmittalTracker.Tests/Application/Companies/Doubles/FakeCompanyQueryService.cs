using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Shared.Dtos;

namespace SubmittalTracker.Tests.Application.Companies.Doubles;

public sealed class FakeCompanyQueryService : ICompanyQueryService
{
    private readonly Dictionary<Guid, CompanyDetailsDto> _companies = new();
    private readonly List<CompanyListItemDto> _activeCompanies = new();

    public void Seed(CompanyDetailsDto company) => _companies[company.CompanyId] = company;

    public void SeedActive(CompanyListItemDto company) => _activeCompanies.Add(company);

    public Task<PagedResult<CompanyListItemDto>> ListAsync(
        CompanyListFilter filter, int page, int pageSize, CancellationToken ct = default)
        => Task.FromResult(PagedResult<CompanyListItemDto>.Empty(page, pageSize));

    public Task<CompanyDetailsDto?> GetByIdAsync(Guid companyId, CancellationToken ct = default)
        => Task.FromResult(_companies.GetValueOrDefault(companyId));

    public Task<IReadOnlyList<CompanyListItemDto>> GetActiveAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<CompanyListItemDto>>(_activeCompanies.ToList());
}