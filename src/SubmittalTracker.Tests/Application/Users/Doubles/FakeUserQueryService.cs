using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;

namespace SubmittalTracker.Tests.Application.Users.Doubles;

public sealed class FakeUserQueryService : IUserQueryService
{
    private readonly Dictionary<Guid, UserDetailsDto> _users = new();

    public void Seed(UserDetailsDto user) => _users[user.UserId] = user;

    public Task<PagedResult<UserListItemDto>> ListAsync(
        UserListFilter filter, int page, int pageSize, CancellationToken ct = default)
        => Task.FromResult(PagedResult<UserListItemDto>.Empty(page, pageSize));

    public Task<UserDetailsDto?> GetByIdAsync(Guid userId, CancellationToken ct = default)
        => Task.FromResult(_users.GetValueOrDefault(userId));

    public Task<int> CountAsync(CancellationToken ct = default)
        => Task.FromResult(_users.Count);
}