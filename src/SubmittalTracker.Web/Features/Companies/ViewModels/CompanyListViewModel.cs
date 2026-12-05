using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Companies.ViewModels;

public sealed class CompanyListViewModel
{
    public string? SearchTerm { get; init; }
    public CompanyStatus? StatusFilter { get; init; }
    public CompanyType? TypeFilter { get; init; }
    public PagedListViewModel<CompanyListItemViewModel> Pager { get; init; } = null!;
}

public sealed class CompanyListItemViewModel
{
    public Guid CompanyId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string TypeLabel { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;

    public static CompanyListItemViewModel From(CompanyListItemDto dto) => new()
    {
        CompanyId = dto.CompanyId,
        Name = dto.Name,
        TypeLabel = FormatType(dto.Type),
        StatusBadge = StatusBadgeViewModel.From(dto.Status)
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