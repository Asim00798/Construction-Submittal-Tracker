using SubmittalTracker.Domain.Companies.Enums;

namespace SubmittalTracker.Application.Companies.Dtos;

public sealed record CompanyListItemDto
{
    public Guid CompanyId { get; init; }
    public string Name { get; init; } = null!;
    public CompanyType Type { get; init; }
    public CompanyStatus Status { get; init; }
}