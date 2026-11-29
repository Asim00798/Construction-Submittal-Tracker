using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Shared.Dtos;

namespace SubmittalTracker.Application.Companies.Contracts;

public interface ICompaniesService
{
    Task<CreateCompanyResult> CreateCompanyAsync(CreateCompanyRequest request, CancellationToken ct = default);
    Task UpdateContactAsync(Guid companyId, string? name, string? phone, string? email, string? notes, CancellationToken ct = default);
    Task ArchiveAsync(Guid companyId, CancellationToken ct = default);
    Task ReactivateAsync(Guid companyId, CancellationToken ct = default);
}