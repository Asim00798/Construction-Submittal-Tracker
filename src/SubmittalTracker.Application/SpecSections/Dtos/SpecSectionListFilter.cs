using SubmittalTracker.Domain.SpecSections.Enums;

namespace SubmittalTracker.Application.SpecSections.Dtos;

public sealed record SpecSectionListFilter
{
    public SpecSectionStatus? Status { get; init; }
    public string? SearchTerm { get; init; }
}