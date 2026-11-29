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
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ProjectsService> _logger;

    public ProjectsService(
        IProjectRepository repository,
        IProjectQueryService query,
        ISpecSectionQueryService specSections,
        ISubmittalQueryService submittals,
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        ILogger<ProjectsService> logger)
    {
        _repository = repository;
        _query = query;
        _specSections = specSections;
        _submittals = submittals;
        _uow = uow;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<CreateProjectResult> CreateProjectAsync(
        CreateProjectRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureInRole(UserRole.ProjectManager);

        return await _uow.ExecuteInTransactionAsync(async _ =>
        {
            var project = Project.Create(
                request.Number, request.Name, request.DefaultReviewPeriodDays);

            _repository.Add(project);

            _logger.LogInformation(
                "Project {ProjectId} ({Number}) created by {ActorUserId}",
                project.Id, project.Number, _currentUser.UserId);

            return await Task.FromResult(new CreateProjectResult { ProjectId = project.Id });
        }, ct);
    }

    public async Task ChangeReviewPeriodAsync(Guid projectId, int newDays, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            project.ChangeDefaultReviewPeriod(newDays);

            _logger.LogInformation(
                "Project {ProjectId} review period changed to {Days} days by {ActorUserId}",
                projectId, newDays, _currentUser.UserId);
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

            // CROSS-009
            if (await _submittals.HasNonTerminalSubmittalsAsync(projectId, innerCt))
                throw new InvariantViolationException(
                    "Cannot archive a project with non-terminal submittals.");

            project.Archive();

            _logger.LogInformation(
                "Project {ProjectId} archived by {ActorUserId}",
                projectId, _currentUser.UserId);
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

            project.Reactivate();

            _logger.LogInformation(
                "Project {ProjectId} reactivated by {ActorUserId}",
                projectId, _currentUser.UserId);
            return true;
        }, ct);
    }

    public async Task SelectSpecSectionAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var spec = await _specSections.GetByIdAsync(specSectionId, innerCt)
                ?? throw new NotFoundException(nameof(SpecSection), specSectionId);

            if (spec.Status != Domain.SpecSections.Enums.SpecSectionStatus.Active)
                throw new InvariantViolationException(
                    "Cannot select an archived spec section for a project.");

            var actorId = _currentUser.UserId!.Value;
            project.SelectSpecSection(specSectionId, actorId, DateTimeOffset.UtcNow);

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

            // CROSS-005: cannot deselect while any submittal references the spec section.
            // Note: this check needs a submittal-specific query; using GetSubmittalsBySpecSection
            // is not implemented yet — deferred to Phase 11.5 (SubmittalListFilter supports it).

            project.DeselectSpecSection(specSectionId);

            _logger.LogInformation(
                "SpecSection {SpecSectionId} deselected from project {ProjectId} by {ActorUserId}",
                specSectionId, projectId, _currentUser.UserId);
            return true;
        }, ct);
    }

    public async Task AddMemberAsync(
        Guid projectId, Guid userId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var project = await _repository.GetByIdAsync(projectId, innerCt)
                ?? throw new NotFoundException(nameof(Project), projectId);

            var actorId = _currentUser.UserId!.Value;
            project.AddMember(userId, actorId, DateTimeOffset.UtcNow);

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

            project.RemoveMember(userId);

            _logger.LogInformation(
                "User {UserId} removed from project {ProjectId} by {ActorUserId}",
                userId, projectId, _currentUser.UserId);
            return true;
        }, ct);
    }

    private void EnsureAuthenticated()
    {
        if (!_currentUser.IsAuthenticated)
            throw new AuthorizationException("Authentication required.");
    }

    private void EnsureInRole(UserRole required)
    {
        var role = _currentUser.Role;
        if (role != required)
            throw new AuthorizationException(
                $"Operation requires role '{required}'; current role is '{role?.ToString() ?? "none"}'.");
    }
}