using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Users.Services;

public sealed class UsersService : IUsersService
{
    private readonly IUserRepository _repository;
    private readonly IUserQueryService _query;
    private readonly IUserProvisioningService _provisioning;
    private readonly ISubmittalQueryService _submittals;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserSessionManager _sessions;
    private readonly ILogger<UsersService> _logger;

    public UsersService(
        IUserRepository repository,
        IUserQueryService query,
        IUserProvisioningService provisioning,
        ISubmittalQueryService submittals,
        IUnitOfWork uow,
        IClock clock,
        ICurrentUserService currentUser,
        IUserSessionManager sessions,
        ILogger<UsersService> logger)
    {
        _repository = repository;
        _query = query;
        _provisioning = provisioning;
        _submittals = submittals;
        _uow = uow;
        _clock = clock;
        _currentUser = currentUser;
        _sessions = sessions;
        _logger = logger;
    }

    public async Task<CreateUserResult> CreateUserAsync(
        CreateUserRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureInRole(UserRole.SystemAdministrator);

        if (string.IsNullOrWhiteSpace(request.InitialPassword))
            throw new InvariantViolationException("Initial password is required.");

        // Application-level uniqueness pre-check (still enforced by DB unique index UC-03).
        var existing = await _repository.GetByEmailAsync(request.Email, ct);
        if (existing is not null)
            throw new ConflictException($"A user with email '{request.Email}' already exists.");

        // IUserProvisioningService coordinates Identity + business User creation atomically.
        // It handles its own transaction, so we do not wrap in ExecuteInTransactionAsync.
        var user = await _provisioning.CreateUserAsync(
            request.Email, request.DisplayName, request.Role, request.InitialPassword, ct);

        // Never log the password.
        _logger.LogInformation(
            "User {UserId} created with role {Role} by {ActorUserId}",
            user.Id, user.Role, _currentUser.UserId);

        return new CreateUserResult { UserId = user.Id };
    }

    public async Task DeactivateAsync(Guid userId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        var actorId = _currentUser.UserId!.Value;

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var user = await _repository.GetByIdAsync(userId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Users.Entities.User), userId);

            if (await _submittals.IsAssignedReviewerOnAnyUnderReviewSubmittalAsync(userId, innerCt))
                throw new InvariantViolationException(
                    "Cannot deactivate a user assigned as reviewer on any UnderReview submittal.");

            user.Deactivate(_clock.UtcNow);
            return true;
        }, ct);

        // C4 — session invalidation runs OUTSIDE the transaction.
        // Primary security boundary (login prevention) is already satisfied by deactivation.
        // If Identity is briefly unavailable, we log a warning rather than roll back the
        // deactivation — a deactivated user's cookies will fail validation at the next
        // security-stamp check regardless.
        try
        {
            await _sessions.InvalidateAllAsync(userId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to invalidate sessions for deactivated user {UserId}. " +
                "The user is deactivated and cannot log in; active cookies will expire " +
                "at the next security-stamp validation interval.", userId);
        }

        _logger.LogInformation(
            "User {UserId} deactivated by {ActorUserId}", userId, actorId);
    }

    public async Task ReactivateAsync(Guid userId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var user = await _repository.GetByIdAsync(userId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Users.Entities.User), userId);

            user.Reactivate();

            _logger.LogInformation(
                "User {UserId} reactivated by {ActorUserId}", userId, _currentUser.UserId);
            return true;
        }, ct);
    }

    private void EnsureInRole(UserRole required)
    {
        var role = _currentUser.Role;
        if (role != required)
            throw new AuthorizationException(
                $"Operation requires role '{required}'; current role is '{role?.ToString() ?? "none"}'.");
    }
}