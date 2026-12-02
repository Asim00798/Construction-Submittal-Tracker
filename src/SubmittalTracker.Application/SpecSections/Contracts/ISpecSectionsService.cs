using SubmittalTracker.Application.SpecSections.Dtos;

namespace SubmittalTracker.Application.SpecSections.Contracts;

/// <summary>
/// Write operations for the SpecSections catalog.
/// Read operations live on <see cref="ISpecSectionQueryService"/> per ADR-0004
/// (2026-12-01 amendment: feature services handle writes only; reads are served
/// by query contracts injected directly into controllers).
/// </summary>
public interface ISpecSectionsService
{
    Task<CreateSpecSectionResult> CreateAsync(CreateSpecSectionRequest request, CancellationToken ct = default);
    Task RenameAsync(Guid specSectionId, string newTitle, CancellationToken ct = default);
    Task ArchiveAsync(Guid specSectionId, CancellationToken ct = default);
    Task ReactivateAsync(Guid specSectionId, CancellationToken ct = default);
}