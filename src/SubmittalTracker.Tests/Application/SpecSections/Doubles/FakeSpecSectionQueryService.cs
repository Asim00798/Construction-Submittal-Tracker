using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;

namespace SubmittalTracker.Tests.Application.SpecSections.Doubles;

public sealed class FakeSpecSectionQueryService : ISpecSectionQueryService
{
    private readonly Dictionary<Guid, SpecSectionDetailsDto> _sections = new();
    private readonly List<SpecSectionListItemDto> _active = new();
    private readonly Dictionary<Guid, List<SpecSectionListItemDto>> _forProject = new();

    public void Seed(SpecSectionDetailsDto section) => _sections[section.SpecSectionId] = section;

    public void SeedActive(SpecSectionListItemDto section) => _active.Add(section);

    public void SeedForProject(Guid projectId, SpecSectionListItemDto section)
    {
        if (!_forProject.TryGetValue(projectId, out var list))
            _forProject[projectId] = list = new();
        list.Add(section);
    }

    public Task<PagedResult<SpecSectionListItemDto>> ListAsync(
        SpecSectionListFilter filter, int page, int pageSize, CancellationToken ct = default)
        => Task.FromResult(PagedResult<SpecSectionListItemDto>.Empty(page, pageSize));

    public Task<SpecSectionDetailsDto?> GetByIdAsync(Guid specSectionId, CancellationToken ct = default)
        => Task.FromResult(_sections.GetValueOrDefault(specSectionId));

    public Task<IReadOnlyList<SpecSectionListItemDto>> GetActiveAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<SpecSectionListItemDto>>(_active.ToList());

    public Task<IReadOnlyList<SpecSectionListItemDto>> GetForProjectAsync(
        Guid projectId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<SpecSectionListItemDto>>(
            _forProject.GetValueOrDefault(projectId) ?? new List<SpecSectionListItemDto>());
}