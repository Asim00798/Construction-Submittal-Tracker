using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Companies.Details;

public sealed class CompanyDetailsViewModel
{
    public Guid CompanyId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string TypeLabel { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;
    public string? ContactName { get; init; }
    public string? ContactPhone { get; init; }
    public string? ContactEmail { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    public bool IsActive { get; init; }

    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();

    public static CompanyDetailsViewModel From(CompanyDetailsDto dto) => new()
    {
        CompanyId = dto.CompanyId,
        Name = dto.Name,
        TypeLabel = FormatType(dto.Type),
        StatusBadge = StatusBadgeViewModel.From(dto.Status),
        ContactName = dto.ContactName,
        ContactPhone = dto.ContactPhone,
        ContactEmail = dto.ContactEmail,
        Notes = dto.Notes,
        CreatedAt = dto.CreatedAt,
        IsActive = dto.Status == CompanyStatus.Active,
        Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Companies", "/Companies"),
            BreadcrumbItem.Current(dto.Name)
        }
    };

    private static string FormatType(CompanyType type) => type switch
    {
        CompanyType.GeneralContractor => "General Contractor",
        CompanyType.Subcontractor => "Subcontractor",
        CompanyType.Supplier => "Supplier",
        CompanyType.Consultant => "Consultant",
        CompanyType.Other => "Other",
        _ => type.ToString()
    };
}