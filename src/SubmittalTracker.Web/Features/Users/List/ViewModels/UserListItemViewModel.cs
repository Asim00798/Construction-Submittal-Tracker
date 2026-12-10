using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Shared.Formatters;
using SubmittalTracker.Web.Shared.ViewModels.Status;

namespace SubmittalTracker.Web.Features.Users.List.ViewModels
{
    public sealed class UserListItemViewModel
    {
        public Guid UserId { get; init; }
        public string DisplayName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string RoleLabel { get; init; } = string.Empty;
        public StatusBadgeViewModel StatusBadge { get; init; } = null!;
        public bool IsActive { get; init; }

        public static UserListItemViewModel From(UserListItemDto dto) => new()
        {
            UserId = dto.UserId,
            DisplayName = dto.DisplayName,
            Email = dto.Email,
            RoleLabel = RoleLabelFormatter.Format(dto.Role),
            StatusBadge = StatusBadgeViewModel.From(dto.Status),
            IsActive = dto.Status == UserStatus.Active
        };
    }
}
