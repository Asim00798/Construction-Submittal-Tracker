using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.SpecSections.Details.ViewModels;

public sealed class SpecSectionDetailsViewModel
{
    public Guid SpecSectionId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;
    public DateTimeOffset CreatedAt { get; init; }
    public bool IsActive { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();

    public static SpecSectionDetailsViewModel From(SpecSectionDetailsDto dto) => new()
    {
        SpecSectionId = dto.SpecSectionId,
        Code = dto.Code,
        Title = dto.Title,
        StatusBadge = StatusBadgeViewModel.From(dto.Status),
        CreatedAt = dto.CreatedAt,
        IsActive = dto.Status == SpecSectionStatus.Active,
        Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Spec sections", "/SpecSections"),
            BreadcrumbItem.Current($"{dto.Code} - {dto.Title}")
        }
    };
}