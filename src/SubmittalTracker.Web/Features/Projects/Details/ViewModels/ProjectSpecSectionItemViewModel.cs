using SubmittalTracker.Application.SpecSections.Dtos;

namespace SubmittalTracker.Web.Features.Projects.Details.ViewModels;
public sealed class ProjectSpecSectionItemViewModel
{
    public Guid SpecSectionId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;

    public static ProjectSpecSectionItemViewModel From(SpecSectionListItemDto dto) => new()
    {
        SpecSectionId = dto.SpecSectionId,
        Code = dto.Code,
        Title = dto.Title
    };
}