using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Application.Dashboard.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Users.Contracts;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Dashboard.Queries;

/// <summary>
/// Dashboard composition — no direct DbContext access.
/// v1 returns the current user's role and empty reminder collections.
/// Rich per-role summaries and reminder lists (WS-QRY-001) land in Phase 11.5,
/// once ISubmittalQueryService exposes the filtered list/count methods and the
/// submittal listing page needs the same filters.
/// </summary>
public sealed class DashboardQueryService : IDashboardQueryService
{
    private readonly ICurrentUserService _currentUser;

    public DashboardQueryService(ICurrentUserService currentUser) => _currentUser = currentUser;

    public Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.UserId
            ?? throw new AuthorizationException("Dashboard requires an authenticated user.");
        var role = _currentUser.Role
            ?? throw new AuthorizationException("Dashboard requires a role.");

        return Task.FromResult(new DashboardSummaryDto
        {
            CurrentUserId = userId,
            CurrentRole = role
        });
    }

    public Task<RemindersDto> GetRemindersAsync(CancellationToken ct = default)
    {
        // v1: no rich reminders. Restored in Phase 11.5 alongside the submittal
        // listing page, which will add the filtered query methods this depends on.
        return Task.FromResult(new RemindersDto());
    }
}