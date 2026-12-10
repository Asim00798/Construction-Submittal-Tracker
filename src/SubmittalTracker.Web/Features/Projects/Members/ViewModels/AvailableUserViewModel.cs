namespace SubmittalTracker.Web.Features.Projects.AddMember.ViewModels
{
    public sealed class AvailableUserViewModel
    {
        public Guid UserId { get; init; }
        public string DisplayName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string RoleLabel { get; init; } = string.Empty;
    }
}
