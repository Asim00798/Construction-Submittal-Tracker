using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Users.Dtos;

namespace SubmittalTracker.Application.Users.Contracts;

public interface IUserQueryService
{
    Task<PagedResult<UserListItemDto>> ListAsync(
        UserListFilter filter, int page, int pageSize, CancellationToken ct = default);

    Task<UserDetailsDto?> GetByIdAsync(Guid userId, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);
}