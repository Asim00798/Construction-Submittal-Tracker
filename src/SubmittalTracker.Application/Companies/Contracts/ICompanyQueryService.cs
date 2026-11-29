using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Shared.Dtos;

namespace SubmittalTracker.Application.Companies.Contracts;

public interface ICompanyQueryService
{
    Task<PagedResult<CompanyListItemDto>> ListAsync(
        CompanyListFilter filter, int page, int pageSize, CancellationToken ct = default);

    Task<CompanyDetailsDto?> GetByIdAsync(Guid companyId, CancellationToken ct = default);

    Task<IReadOnlyList<CompanyListItemDto>> GetActiveAsync(CancellationToken ct = default);
}