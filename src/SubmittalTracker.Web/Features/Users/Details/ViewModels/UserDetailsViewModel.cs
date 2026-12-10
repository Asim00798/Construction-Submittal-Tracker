using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Shared.Formatters;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Users.Details.ViewModels;

public sealed class UserDetailsViewModel
{
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string RoleLabel { get; init; } = string.Empty;
    public StatusBadgeViewModel StatusBadge { get; init; } = null!;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? DeactivatedAt { get; init; }
    public bool IsActive { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = Array.Empty<BreadcrumbItem>();

    public static UserDetailsViewModel From(UserDetailsDto dto) => new()
    {
        UserId = dto.UserId,
        DisplayName = dto.DisplayName,
        Email = dto.Email,
        RoleLabel = RoleLabelFormatter.Format(dto.Role),
        StatusBadge = StatusBadgeViewModel.From(dto.Status),
        CreatedAt = dto.CreatedAt,
        DeactivatedAt = dto.DeactivatedAt,
        IsActive = dto.Status == UserStatus.Active,
        Breadcrumbs = new[]
        {
            BreadcrumbItem.Link("Users", "/Users"),
            BreadcrumbItem.Current(dto.DisplayName)
        }
    };
}