namespace SubmittalTracker.Application.Companies.Dtos;

public sealed record CreateCompanyResult
{
    public Guid CompanyId { get; init; }
}