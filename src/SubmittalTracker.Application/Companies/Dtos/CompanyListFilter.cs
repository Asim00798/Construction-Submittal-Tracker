using SubmittalTracker.Domain.Companies.Enums;

namespace SubmittalTracker.Application.Companies.Dtos;

public sealed record CompanyListFilter
{
    public CompanyStatus? Status { get; init; }
    public CompanyType? Type { get; init; }
    public string? SearchTerm { get; init; }
}