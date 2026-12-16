using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;

namespace SubmittalTracker.Tests.Application.Submittals.Doubles;

public sealed class FakeSubmittalRepository : ISubmittalRepository
{
    private readonly Dictionary<Guid, Submittal> _submittals = new();

    public void Seed(Submittal submittal) => _submittals[submittal.Id] = submittal;

    public Task<Submittal?> GetByIdAsync(Guid submittalId, CancellationToken ct = default)
        => Task.FromResult(_submittals.GetValueOrDefault(submittalId));

    public Task<int> GetMaxSequenceAsync(
        Guid projectId, SpecSectionCode specSectionCode, CancellationToken ct = default)
    {
        var max = _submittals.Values
            .Where(s => s.ProjectId == projectId
                        && s.Number.SpecSectionCode.Code == specSectionCode.Code)
            .Select(s => (int?)s.Number.Sequence)
            .Max() ?? 0;

        return Task.FromResult(max);
    }

    public void Add(Submittal submittal) => _submittals[submittal.Id] = submittal;

    public void Remove(Submittal submittal) => _submittals.Remove(submittal.Id);
}