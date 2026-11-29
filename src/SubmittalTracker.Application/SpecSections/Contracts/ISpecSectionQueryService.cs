using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.SpecSections.Dtos;

namespace SubmittalTracker.Application.SpecSections.Contracts;

public interface ISpecSectionQueryService
{
    Task<PagedResult<SpecSectionListItemDto>> ListAsync(
        SpecSectionListFilter filter, int page, int pageSize, CancellationToken ct = default);

    Task<SpecSectionDetailsDto?> GetByIdAsync(Guid specSectionId, CancellationToken ct = default);

    Task<IReadOnlyList<SpecSectionListItemDto>> GetActiveAsync(CancellationToken ct = default);

    Task<IReadOnlyList<SpecSectionListItemDto>> GetForProjectAsync(Guid projectId, CancellationToken ct = default);
}