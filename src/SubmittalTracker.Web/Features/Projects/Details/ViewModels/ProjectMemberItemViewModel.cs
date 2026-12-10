using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Web.Shared.Formatters;

namespace SubmittalTracker.Web.Features.Projects.Details.ViewModels;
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