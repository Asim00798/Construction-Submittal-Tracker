using SubmittalTracker.Domain.SpecSections.Entities;

namespace SubmittalTracker.Application.SpecSections.Contracts;

public interface ISpecSectionRepository
{
    Task<SpecSection?> GetByIdAsync(Guid specSectionId, CancellationToken ct = default);
    void Add(SpecSection specSection);
    void Remove(SpecSection specSection);
}