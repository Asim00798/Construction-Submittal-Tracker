using SubmittalTracker.Application.Dashboard.Contracts;
using SubmittalTracker.Application.Dashboard.Dtos;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Submittals.Enums;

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

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.UserId
            ?? throw new AuthorizationException("Dashboard requires an authenticated user.");
        var role = _currentUser.Role
            ?? throw new AuthorizationException("Dashboard requires a role.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return role switch
        {
            Domain.Users.Enums.UserRole.Submitter => await BuildSubmitterSummaryAsync(userId, ct),
            Domain.Users.Enums.UserRole.ProjectManager => await BuildPmSummaryAsync(userId, today, ct),
            Domain.Users.Enums.UserRole.TechnicalReviewer => await BuildReviewerSummaryAsync(userId, today, ct),
            Domain.Users.Enums.UserRole.SystemAdministrator => await BuildAdminSummaryAsync(today, ct),
            _ => new DashboardSummaryDto { CurrentUserId = userId, CurrentRole = role }
        };
    }

    public async Task<RemindersDto> GetRemindersAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.UserId
            ?? throw new AuthorizationException("Dashboard requires an authenticated user.");
        var role = _currentUser.Role
            ?? throw new AuthorizationException("Dashboard requires a role.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return role switch
        {
            Domain.Users.Enums.UserRole.Submitter => await BuildSubmitterRemindersAsync(userId, ct),
            Domain.Users.Enums.UserRole.ProjectManager => await BuildPmRemindersAsync(userId, today, ct),
            Domain.Users.Enums.UserRole.TechnicalReviewer => await BuildReviewerRemindersAsync(userId, today, ct),
            Domain.Users.Enums.UserRole.SystemAdministrator => await BuildAdminRemindersAsync(today, ct),
            _ => new RemindersDto()
        };
    }

    // ── Submitter ────────────────────────────────────────────────────

    private async Task<DashboardSummaryDto> BuildSubmitterSummaryAsync(
        Guid userId, CancellationToken ct)
    {
        var draft = await CountAsync(new SubmittalListFilter
        {
            Status = SubmittalStatus.Draft,
            MemberUserId = userId
        }, ct);

        var revisionRequired = await CountAsync(new SubmittalListFilter
        {
            Status = SubmittalStatus.RevisionRequired,
            MemberUserId = userId
        }, ct);

        var awaitingAck = await CountAsync(new SubmittalListFilter
        {
            Status = SubmittalStatus.AwaitingAcknowledgement,
            MemberUserId = userId
        }, ct);

        return new DashboardSummaryDto
        {
            CurrentUserId = userId,
            CurrentRole = Domain.Users.Enums.UserRole.Submitter,
            DraftCount = draft,
            RevisionRequiredCount = revisionRequired,
            AwaitingAcknowledgementCount = awaitingAck
        };
    }

    private async Task<RemindersDto> BuildSubmitterRemindersAsync(
        Guid userId, CancellationToken ct)
    {
        return new RemindersDto
        {
            RevisionRequiredForSubmitter = await ReminderListAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.RevisionRequired,
                MemberUserId = userId
            }, ct),
            AwaitingAcknowledgementForSubmitter = await ReminderListAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.AwaitingAcknowledgement,
                MemberUserId = userId
            }, ct)
        };
    }

    // ── ProjectManager ───────────────────────────────────────────────

    private async Task<DashboardSummaryDto> BuildPmSummaryAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new DashboardSummaryDto
        {
            CurrentUserId = userId,
            CurrentRole = Domain.Users.Enums.UserRole.ProjectManager,
            AwaitingReviewerAssignmentCount = await CountAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.Submitted,
                MemberUserId = userId
            }, ct),
            UnderReviewInMyProjectsCount = await CountAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.UnderReview,
                MemberUserId = userId
            }, ct),
            OverdueInMyProjectsCount = await CountAsync(new SubmittalListFilter
            {
                Overdue = true,
                Today = today,
                MemberUserId = userId
            }, ct)
        };
    }

    private async Task<RemindersDto> BuildPmRemindersAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new RemindersDto
        {
            AwaitingReviewerAssignment = await ReminderListAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.Submitted,
                MemberUserId = userId
            }, ct),
            OverdueInMyProjects = await ReminderListAsync(new SubmittalListFilter
            {
                Overdue = true,
                Today = today,
                MemberUserId = userId
            }, ct)
        };
    }

    // ── TechnicalReviewer ────────────────────────────────────────────

    private async Task<DashboardSummaryDto> BuildReviewerSummaryAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new DashboardSummaryDto
        {
            CurrentUserId = userId,
            CurrentRole = Domain.Users.Enums.UserRole.TechnicalReviewer,
            AssignedToMeCount = await CountAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.UnderReview,
                ReviewerUserId = userId
            }, ct),
            OverdueAssignedToMeCount = await CountAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.UnderReview,
                ReviewerUserId = userId,
                Overdue = true,
                Today = today
            }, ct)
        };
    }

    private async Task<RemindersDto> BuildReviewerRemindersAsync(
        Guid userId, DateOnly today, CancellationToken ct)
    {
        return new RemindersDto
        {
            AssignedToMe = await ReminderListAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.UnderReview,
                ReviewerUserId = userId
            }, ct),
            OverdueAssignedToMe = await ReminderListAsync(new SubmittalListFilter
            {
                Status = SubmittalStatus.UnderReview,
                ReviewerUserId = userId,
                Overdue = true,
                Today = today
            }, ct)
        };
    }

    // ── SystemAdministrator ──────────────────────────────────────────

    private async Task<DashboardSummaryDto> BuildAdminSummaryAsync(
        DateOnly today, CancellationToken ct)
    {
        var users = await _users.ListAsync(new UserListFilter(), page: 1, pageSize: 1, ct);
        var activeProjects = await _projects.ListAsync(
            new ProjectListFilter { Status = Domain.Projects.Enums.ProjectStatus.Active },
            page: 1, pageSize: 1, ct);

        return new DashboardSummaryDto
        {
            CurrentRole = Domain.Users.Enums.UserRole.SystemAdministrator,
            TotalUsersCount = users.TotalCount,
            TotalActiveProjectsCount = activeProjects.TotalCount,
            TotalActiveSubmittalsCount = await CountAsync(new SubmittalListFilter
            {
                NonTerminalOnly = true
            }, ct),
            TotalSystemOverdueCount = await CountAsync(new SubmittalListFilter
            {
                Overdue = true,
                Today = today
            }, ct)
        };
    }

    private async Task<RemindersDto> BuildAdminRemindersAsync(
        DateOnly today, CancellationToken ct)
    {
        return new RemindersDto
        {
            SystemWideOverdue = await ReminderListAsync(new SubmittalListFilter
            {
                Overdue = true,
                Today = today
            }, ct)
        };
    }

    // ── Helpers ──────────────────────────────────────────────────────

    private async Task<int> CountAsync(SubmittalListFilter filter, CancellationToken ct)
    {
        var result = await _submittals.ListAsync(filter, page: 1, pageSize: 1, ct);
        return result.TotalCount;
    }

    private async Task<IReadOnlyList<SubmittalListItemDto>> ReminderListAsync(
        SubmittalListFilter filter, CancellationToken ct)
    {
        var result = await _submittals.ListAsync(filter, page: 1, pageSize: ReminderPageSize, ct);
        return result.Items;
    }
}