using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Users.Dtos;

namespace SubmittalTracker.Application.Users.Contracts;

public interface IUsersService
{
    // Writes
    Task<CreateUserResult> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task DeactivateAsync(Guid userId, CancellationToken ct = default);
    Task ReactivateAsync(Guid userId, CancellationToken ct = default);
}