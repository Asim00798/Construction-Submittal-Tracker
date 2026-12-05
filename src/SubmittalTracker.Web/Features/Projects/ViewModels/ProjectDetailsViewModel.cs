using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Web.Shared.ViewModels;

namespace SubmittalTracker.Web.Features.Projects.ViewModels;

public sealed class ProjectDetailsViewModel
{
    public Guid ProjectId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int DefaultReviewPeriodDays { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;
    public bool IsActive { get; init; }

    public IReadOnlyList<ProjectMemberItemViewModel> Members { get; init; } = Array.Empty<ProjectMemberItemViewModel>();
    public IReadOnlyList<ProjectSpecSectionItemViewModel> SpecSections { get; init; } = Array.Empty<ProjectSpecSectionItemViewModel>();

    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();

    public static ProjectDetailsViewModel From(
        ProjectDetailsDto dto,
        IReadOnlyList<ProjectMemberDto> members,
        IReadOnlyList<SpecSectionListItemDto> specSections)
    {
        return new ProjectDetailsViewModel
        {
            ProjectId = dto.ProjectId,
            Number = dto.Number,
            Name = dto.Name,
            DefaultReviewPeriodDays = dto.DefaultReviewPeriodDays,
            CreatedAt = dto.CreatedAt,
            StatusBadge = StatusBadgeViewModel.From(dto.Status),
            IsActive = dto.Status == ProjectStatus.Active,
            Members = members.Select(ProjectMemberItemViewModel.From).ToList(),
            SpecSections = specSections.Select(ProjectSpecSectionItemViewModel.From).ToList(),
            Breadcrumbs = new[]
            {
                BreadcrumbItem.Link("Projects", "/Projects"),
                BreadcrumbItem.Current(dto.Name)
            }
        };
    }
}

public sealed class ProjectMemberItemViewModel
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string RoleLabel { get; init; } = string.Empty;
    public DateTimeOffset AddedAt { get; init; }

    public static ProjectMemberItemViewModel From(ProjectMemberDto dto) => new()
    {
        UserId = dto.UserId,
        DisplayName = dto.DisplayName,
        Email = dto.Email,
        RoleLabel = RoleLabelFormatter.Format(dto.Role),
        AddedAt = dto.AddedAt
    };
}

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