using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;

namespace SubmittalTracker.Application.Submittals.Contracts;

public interface ISubmittalRepository
{
    /// <summary>Loads the full aggregate graph (revisions, reviews, documents, audit records).</summary>
    Task<Submittal?> GetByIdAsync(Guid submittalId, CancellationToken ct = default);

    /// <summary>Highest existing sequence for the given (project, spec section code), or 0 if none.</summary>
    Task<int> GetMaxSequenceAsync(
        Guid projectId, SpecSectionCode specSectionCode, CancellationToken ct = default);

    void Add(Submittal submittal);
    void Remove(Submittal submittal);
}