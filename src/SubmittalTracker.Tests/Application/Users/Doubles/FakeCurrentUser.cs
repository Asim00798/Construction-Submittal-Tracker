using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Tests.Application.Users.Doubles;

public sealed class FakeCurrentUser : ICurrentUserService
{
    public Guid? UserId { get; set; }
    public UserRole? Role { get; set; }
    public string? Email { get; set; }
    public bool IsAuthenticated => UserId.HasValue && Role.HasValue;

    public List<Guid> ProjectMemberships { get; } = new();

    public void SignIn(Guid userId, UserRole role, string? email = null)
    {
        UserId = userId;
        Role = role;
        Email = email;
    }

    public Task<IReadOnlyList<Guid>> GetProjectMembershipsAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Guid>>(ProjectMemberships.ToList());
}