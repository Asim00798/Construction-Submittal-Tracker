using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.SpecSections.Dtos;

namespace SubmittalTracker.Application.SpecSections.Contracts;

public interface ISpecSectionsService
{
    Task<PagedResult<SpecSectionListItemDto>> ListAsync(SpecSectionListFilter filter, int page, int pageSize, CancellationToken ct = default);
    Task<SpecSectionDetailsDto?> GetByIdAsync(Guid specSectionId, CancellationToken ct = default);
    Task<IReadOnlyList<SpecSectionListItemDto>> GetActiveAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SpecSectionListItemDto>> GetForProjectAsync(Guid projectId, CancellationToken ct = default);

    Task<CreateSpecSectionResult> CreateAsync(CreateSpecSectionRequest request, CancellationToken ct = default);
    Task RenameAsync(Guid specSectionId, string newTitle, CancellationToken ct = default);
    Task ArchiveAsync(Guid specSectionId, CancellationToken ct = default);
    Task ReactivateAsync(Guid specSectionId, CancellationToken ct = default);
}