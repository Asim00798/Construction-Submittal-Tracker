using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Projects.Services;

public sealed class ProjectsService : IProjectsService
{
    private readonly IProjectRepository _repository;
    private readonly IProjectQueryService _query;
    private readonly ISpecSectionQueryService _specSections;
    private readonly ISubmittalQueryService _submittals;
    private readonly IUserQueryService _users;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ProjectsService> _logger;

    public ProjectsService(
        IProjectRepository repository,
        IProjectQueryService query,
        ISpecSectionQueryService specSections,
        ISubmittalQueryService submittals,
        IUserQueryService users,
        IUnitOfWork uow,
        IClock clock,
        ICurrentUserService currentUser,
        ILogger<ProjectsService> logger)
    {
        _repository = repository;
        _query = query;
        _specSections = specSections;
        _submittals = submittals;
        _users = users;
        _uow = uow;
        _clock = clock;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Project lifecycle ───────────────────────────────────────────

    public async Task<CreateProjectResult> CreateProjectAsync(
    CreateProjectRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureInRole(UserRole.ProjectManager);

        return await _uow.ExecuteInTransactionAsync(innerCt =>
        {
            var project = Project.Create(
                request.Number, request.Name, request.DefaultReviewPeriodDays);

            var actorId = _currentUser.UserId!.Value;

            // Creator auto-membership: without this the creating PM would be locked
            // out of the project they just created — every subsequent PM operation
            // runs EnsureCallerIsProjectMemberAsync (CROSS-010), which would fail.
            project.AddMember(actorId, actorId, _clock.UtcNow);

            _repository.Add(project);

            _logger.LogInformation(
                "Project {ProjectId} ({Number}) created by {ActorUserId}",
                project.Id, project.Number, actorId);

            return Task.FromResult(new CreateProjectResult { ProjectId = project.Id });
        }, ct);
    }

    public async Task ChangeReviewPeriodAsync(Guid projectId, int newDays, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var actorId = await EnsureCallerIsProjectMemberAsync(projectId, innerCt);

            project.ChangeDefaultReviewPeriod(newDays);

            _logger.LogInformation(
                "Project {ProjectId} review period changed to {Days} days by {ActorUserId}",
                projectId, newDays, actorId);
            return true;
        }, ct);
    }

    public async Task ArchiveAsync(Guid projectId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var actorId = await EnsureCallerIsProjectMemberAsync(projectId, innerCt);

            // CROSS-009
            if (await _submittals.HasNonTerminalSubmittalsAsync(projectId, innerCt))
                throw new InvariantViolationException(
                    "Cannot archive a project with non-terminal submittals.");

            project.Archive();

            _logger.LogInformation(
                "Project {ProjectId} archived by {ActorUserId}",
                projectId, actorId);
            return true;
        }, ct);
    }

    public async Task ReactivateAsync(Guid projectId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var actorId = await EnsureCallerIsProjectMemberAsync(projectId, innerCt);

            project.Reactivate();

            _logger.LogInformation(
                "Project {ProjectId} reactivated by {ActorUserId}",
                projectId, actorId);
            return true;
        }, ct);
    }

    // ── Spec-section selection ──────────────────────────────────────

    public async Task SelectSpecSectionAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            // Membership check BEFORE reading spec-section state, so a non-member
            // cannot probe spec-section existence or status via error differences.
            var actorId = await EnsureCallerIsProjectMemberAsync(projectId, innerCt);

            var spec = await _specSections.GetByIdAsync(specSectionId, innerCt)
                ?? throw new NotFoundException(nameof(SpecSection), specSectionId);

            if (spec.Status != Domain.SpecSections.Enums.SpecSectionStatus.Active)
                throw new InvariantViolationException(
                    "Cannot select an archived spec section for a project.");

            project.SelectSpecSection(specSectionId, actorId, _clock.UtcNow);   // ← IClock

            _logger.LogInformation(
                "SpecSection {SpecSectionId} selected for project {ProjectId} by {ActorUserId}",
                specSectionId, projectId, actorId);
            return true;
        }, ct);
    }

    public async Task DeselectSpecSectionAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var actorId = await EnsureCallerIsProjectMemberAsync(projectId, innerCt);

            // CROSS-005
            if (await _submittals.IsSpecSectionReferencedInProjectAsync(
                    projectId, specSectionId, innerCt))
            {
                throw new InvariantViolationException(
                    "Cannot deselect a spec section that is referenced by existing submittals in this project.");
            }

            project.DeselectSpecSection(specSectionId);

            _logger.LogInformation(
                "SpecSection {SpecSectionId} deselected from project {ProjectId} by {ActorUserId}",
                specSectionId, projectId, actorId);
            return true;
        }, ct);
    }

    // ── Membership ──────────────────────────────────────────────────

    public async Task AddMemberAsync(
        Guid projectId, Guid userId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var actorId = await EnsureCallerIsProjectMemberAsync(projectId, innerCt);

            // Target user must exist and be Active before being added.
            // Checked after caller-membership so a non-member cannot probe user existence.
            var targetUser = await _users.GetByIdAsync(userId, innerCt)
                ?? throw new NotFoundException(nameof(Domain.Users.Entities.User), userId);

            if (targetUser.Status != UserStatus.Active)
                throw new InvariantViolationException(
                    "Cannot add a deactivated user to a project.");

            project.AddMember(userId, actorId, _clock.UtcNow);   // ← IClock

            _logger.LogInformation(
                "User {UserId} added to project {ProjectId} by {ActorUserId}",
                userId, projectId, actorId);
            return true;
        }, ct);
    }

    public async Task RemoveMemberAsync(
        Guid projectId, Guid userId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var actorId = await EnsureCallerIsProjectMemberAsync(projectId, innerCt);

            project.RemoveMember(userId);

            _logger.LogInformation(
                "User {UserId} removed from project {ProjectId} by {ActorUserId}",
                userId, projectId, actorId);
            return true;
        }, ct);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private void EnsureInRole(UserRole required)
    {
        var role = _currentUser.Role;
        if (role != required)
            throw new AuthorizationException(
                $"Operation requires role '{required}'; current role is '{role?.ToString() ?? "none"}'.");
    }

    /// <summary>
    /// CROSS-010 — verifies the caller is a member of the project.
    /// Returns the caller's user id so callers can use it for audit logging.
    /// Throws <see cref="AuthorizationException"/> (HTTP 403) if not.
    /// </summary>
    private async Task<Guid> EnsureCallerIsProjectMemberAsync(
        Guid projectId, CancellationToken ct)
    {
        var actorId = _currentUser.UserId!.Value;
        if (!await _query.IsMemberAsync(projectId, actorId, ct))
            throw new AuthorizationException(
                "You must be a member of the project to perform this operation.");
        return actorId;
    }
}