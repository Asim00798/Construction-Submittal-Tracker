using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.SpecSections.ViewModels;

public sealed class SpecSectionListViewModel
{
    public string? SearchTerm { get; init; }
    public SpecSectionStatus? StatusFilter { get; init; }
    public PagedListViewModel<SpecSectionListItemViewModel> Pager { get; init; } = null!;
}

public sealed class SpecSectionListItemViewModel
{
    public Guid SpecSectionId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;

    public static SpecSectionListItemViewModel From(SpecSectionListItemDto dto) => new()
    {
        SpecSectionId = dto.SpecSectionId,
        Code = dto.Code,
        Title = dto.Title,
        StatusBadge = StatusBadgeViewModel.From(dto.Status)
    };
}