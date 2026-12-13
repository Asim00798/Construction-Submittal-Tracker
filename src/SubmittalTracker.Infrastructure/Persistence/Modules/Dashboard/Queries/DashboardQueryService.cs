using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Application.Dashboard.Dtos;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Dashboard.Queries;

public sealed class DashboardQueryService : IDashboardQueryService
{
    private const int ReminderPageSize = 10;

    private readonly ISubmittalQueryService _submittals;
    private readonly IProjectQueryService _projects;
    private readonly IUserQueryService _users;
    private readonly ICurrentUserService _currentUser;

    public DashboardQueryService(
        ISubmittalQueryService submittals,
        IProjectQueryService projects,
        IUserQueryService users,
        ICurrentUserService currentUser)
    {
        _submittals = submittals;
        _projects = projects;
        _users = users;
        _currentUser = currentUser;
    }

    // ══════════════════════════════════════════════════════════════
    // Public API — role dispatch
    // ══════════════════════════════════════════════════════════════

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var (userId, role) = ResolveCurrentUser();
        var today = Today();

        return role switch
        {
            UserRole.Submitter => await BuildSubmitterSummaryAsync(userId, ct),
            UserRole.ProjectManager => await BuildPmSummaryAsync(userId, today, ct),
            UserRole.TechnicalReviewer => await BuildReviewerSummaryAsync(userId, today, ct),
            UserRole.SystemAdministrator => await BuildAdminSummaryAsync(today, ct),
            _ => EmptySummary(userId, role)
        };
    }

    public async Task<RemindersDto> GetRemindersAsync(CancellationToken ct = default)
    {
        var (userId, role) = ResolveCurrentUser();
        var today = Today();

        return role switch
        {
            UserRole.Submitter => await BuildSubmitterRemindersAsync(userId, ct),
            UserRole.ProjectManager => await BuildPmRemindersAsync(userId, today, ct),
            UserRole.TechnicalReviewer => await BuildReviewerRemindersAsync(userId, today, ct),
            UserRole.SystemAdministrator => await BuildAdminRemindersAsync(today, ct),
            _ => new RemindersDto()
        };
    }

    // ══════════════════════════════════════════════════════════════
    // Submitter
    // ══════════════════════════════════════════════════════════════

    private async Task<DashboardSummaryDto> BuildSubmitterSummaryAsync(
        Guid userId, CancellationToken ct)
    {
        return new DashboardSummaryDto
        {
            CurrentUserId = userId,
            CurrentRole = UserRole.Submitter,
            DraftCount = await CountAsync(DraftForMember(userId), ct),
            RevisionRequiredCount = await CountAsync(RevisionRequiredForMember(userId), ct),
            AwaitingAcknowledgementCount = await CountAsync(AwaitingAckForMember(userId), ct)
        };
    }

    private async Task<RemindersDto> BuildSubmitterRemindersAsync(
        Guid userId, CancellationToken ct)
    {
        return new RemindersDto
        {
            RevisionRequiredForSubmitter = await ReminderListAsync(
                RevisionRequiredForMember(userId), ct),
            AwaitingAcknowledgementForSubmitter = await ReminderListAsync(
                AwaitingAckForMember(userId), ct)
        };
    }

    // ══════════════════════════════════════════════════════════════
    // Project Manager
    // ══════════════════════════════════════════════════════════════

    private async Task<DashboardSummaryDto> BuildPmSummaryAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new DashboardSummaryDto
        {
            CurrentUserId = userId,
            CurrentRole = UserRole.ProjectManager,
            AwaitingReviewerAssignmentCount = await CountAsync(SubmittedForMember(userId), ct),
            UnderReviewInMyProjectsCount = await CountAsync(UnderReviewForMember(userId), ct),
            OverdueInMyProjectsCount = await CountAsync(OverdueForMember(userId, today), ct)
        };
    }

    private async Task<RemindersDto> BuildPmRemindersAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new RemindersDto
        {
            AwaitingReviewerAssignment = await ReminderListAsync(
                SubmittedForMember(userId), ct),
            OverdueInMyProjects = await ReminderListAsync(
                OverdueForMember(userId, today), ct)
        };
    }

    // ══════════════════════════════════════════════════════════════
    // Technical Reviewer
    // ══════════════════════════════════════════════════════════════

    private async Task<DashboardSummaryDto> BuildReviewerSummaryAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new DashboardSummaryDto
        {
            CurrentUserId = userId,
            CurrentRole = UserRole.TechnicalReviewer,
            AssignedToMeCount = await CountAsync(AssignedToReviewer(userId), ct),
            OverdueAssignedToMeCount = await CountAsync(OverdueForReviewer(userId, today), ct)
        };
    }

    private async Task<RemindersDto> BuildReviewerRemindersAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new RemindersDto
        {
            AssignedToMe = await ReminderListAsync(AssignedToReviewer(userId), ct),
            OverdueAssignedToMe = await ReminderListAsync(OverdueForReviewer(userId, today), ct)
        };
    }

    // ══════════════════════════════════════════════════════════════
    // System Administrator
    // ══════════════════════════════════════════════════════════════

    private async Task<DashboardSummaryDto> BuildAdminSummaryAsync(
        DateOnly today, CancellationToken ct)
    {
        return new DashboardSummaryDto
        {
            CurrentRole = UserRole.SystemAdministrator,
            TotalUsersCount = await CountUsersAsync(ct),
            TotalActiveProjectsCount = await CountActiveProjectsAsync(ct),
            TotalActiveSubmittalsCount = await CountAsync(NonTerminalSystem(), ct),
            TotalSystemOverdueCount = await CountAsync(OverdueSystem(today), ct)
        };
    }

    private async Task<RemindersDto> BuildAdminRemindersAsync(
        DateOnly today, CancellationToken ct)
    {
        return new RemindersDto
        {
            SystemWideOverdue = await ReminderListAsync(OverdueSystem(today), ct)
        };
    }

    /// <summary>Total tenant user count — queried via the Users list with a page size of 1.</summary>
    private async Task<int> CountUsersAsync(CancellationToken ct)
    {
        var result = await _users.ListAsync(
            new UserListFilter(), page: 1, pageSize: 1, ct);
        return result.TotalCount;
    }

    /// <summary>Total active project count — queried via the Projects list with a page size of 1.</summary>
    private async Task<int> CountActiveProjectsAsync(CancellationToken ct)
    {
        var result = await _projects.ListAsync(
            new ProjectListFilter { Status = ProjectStatus.Active },
            page: 1, pageSize: 1, ct);
        return result.TotalCount;
    }

    // ══════════════════════════════════════════════════════════════
    // Filter builders — shared between Summary and Reminders
    // ══════════════════════════════════════════════════════════════
    //
    // Each filter is built once per role-and-context combination, so the
    // Summary and Reminders methods for the same role reference the exact same
    // filter — ensuring the counts and the underlying lists always agree.

    private static SubmittalListFilter DraftForMember(Guid userId)
        => new() { Status = SubmittalStatus.Draft, MemberUserId = userId };

    private static SubmittalListFilter RevisionRequiredForMember(Guid userId)
        => new() { Status = SubmittalStatus.RevisionRequired, MemberUserId = userId };

    private static SubmittalListFilter AwaitingAckForMember(Guid userId)
        => new() { Status = SubmittalStatus.AwaitingAcknowledgement, MemberUserId = userId };

    private static SubmittalListFilter SubmittedForMember(Guid userId)
        => new() { Status = SubmittalStatus.Submitted, MemberUserId = userId };

    private static SubmittalListFilter UnderReviewForMember(Guid userId)
        => new() { Status = SubmittalStatus.UnderReview, MemberUserId = userId };

    private static SubmittalListFilter OverdueForMember(Guid userId, DateOnly today)
        => new() { Overdue = true, Today = today, MemberUserId = userId };

    private static SubmittalListFilter AssignedToReviewer(Guid userId)
        => new() { Status = SubmittalStatus.UnderReview, ReviewerUserId = userId };

    private static SubmittalListFilter OverdueForReviewer(Guid userId, DateOnly today)
        => new() { Status = SubmittalStatus.UnderReview, ReviewerUserId = userId, Overdue = true, Today = today };

    private static SubmittalListFilter NonTerminalSystem()
        => new() { NonTerminalOnly = true };

    private static SubmittalListFilter OverdueSystem(DateOnly today)
        => new() { Overdue = true, Today = today };

    // ══════════════════════════════════════════════════════════════
    // Shared helpers
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Resolves the authenticated user and role, or throws
    /// <see cref="AuthorizationException"/> if the caller is anonymous.
    /// </summary>
    private (Guid UserId, UserRole Role) ResolveCurrentUser()
    {
        var userId = _currentUser.UserId
            ?? throw new AuthorizationException("Dashboard requires an authenticated user.");
        var role = _currentUser.Role
            ?? throw new AuthorizationException("Dashboard requires a role.");
        return (userId, role);
    }

    /// <summary>Today's date (UTC). Used for overdue calculation.</summary>
    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);

    /// <summary>Fallback summary for an unrecognized role.</summary>
    private static DashboardSummaryDto EmptySummary(Guid userId, UserRole role)
        => new() { CurrentUserId = userId, CurrentRole = role };

    /// <summary>
    /// Counts submittals matching a filter by querying the submittal list with
    /// a page size of 1 and reading its <c>TotalCount</c>.
    /// </summary>
    private async Task<int> CountAsync(SubmittalListFilter filter, CancellationToken ct)
    {
        var result = await _submittals.ListAsync(filter, page: 1, pageSize: 1, ct);
        return result.TotalCount;
    }

    /// <summary>
    /// Loads up to <see cref="ReminderPageSize"/> items matching a filter, for
    /// display in a dashboard reminder list.
    /// </summary>
    private async Task<IReadOnlyList<SubmittalListItemDto>> ReminderListAsync(
        SubmittalListFilter filter, CancellationToken ct)
    {
        var result = await _submittals.ListAsync(
            filter, page: 1, pageSize: ReminderPageSize, ct);
        return result.Items;
    }
}