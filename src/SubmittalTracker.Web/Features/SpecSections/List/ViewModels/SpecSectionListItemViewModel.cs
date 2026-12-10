using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.SpecSections.List.ViewModels
{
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
}
