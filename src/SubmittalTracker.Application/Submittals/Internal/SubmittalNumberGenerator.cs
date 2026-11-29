using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.ValueObjects;

namespace SubmittalTracker.Application.Submittals.Internal;

/// <summary>
/// Generates the next <see cref="SubmittalNumber"/> for a (project, spec section code) pair.
/// Reads the current max sequence; the caller adds one and persists within the same transaction.
/// A concurrent create for the same key causes a unique-constraint violation (UC-06), which
/// should be caught by the Application and surfaced as a <see cref="ConflictException"/>.
/// </summary>
public sealed class SubmittalNumberGenerator
{
    private readonly ISubmittalRepository _repository;

    public SubmittalNumberGenerator(ISubmittalRepository repository) => _repository = repository;

    public async Task<SubmittalNumber> GenerateAsync(
        Guid projectId, SpecSectionCode specSectionCode, CancellationToken ct = default)
    {
        var currentMax = await _repository.GetMaxSequenceAsync(projectId, specSectionCode, ct);
        return SubmittalNumber.Create(specSectionCode, currentMax + 1);
    }
}