using SubmittalTracker.Domain.Companies.Enums;

namespace SubmittalTracker.Application.Companies.Dtos;

public sealed record CompanyDetailsDto
{
    public Guid CompanyId { get; init; }
    public string Name { get; init; } = null!;
    public CompanyType Type { get; init; }
    public CompanyStatus Status { get; init; }
    public string? ContactName { get; init; }
    public string? ContactPhone { get; init; }
    public string? ContactEmail { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}