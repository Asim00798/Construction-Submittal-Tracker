using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Internal;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Submittals.Services;

/// <summary>
/// Feature service for the Submittals module. Write operations only, per ADR-0004
/// (2026-12-01 amendment). Reads live on <see cref="ISubmittalQueryService"/>.
/// <para>
/// Implementation is split into partial classes by concern, mirroring the Domain
/// layer's <c>Submittal.*.cs</c> convention:
/// <list type="bullet">
///   <item><c>SubmittalsService.cs</c> — composition, shared helpers</item>
///   <item><c>SubmittalsService.Drafting.cs</c> — create, draft document management</item>
///   <item><c>SubmittalsService.Submission.cs</c> — initial &amp; subsequent revision submission</item>
///   <item><c>SubmittalsService.Review.cs</c> — reviewer assignment, decisions, acknowledgement</item>
///   <item><c>SubmittalsService.Deadlines.cs</c> — Return-By planning and override</item>
///   <item><c>SubmittalsService.Termination.cs</c> — withdraw, abandon</item>
/// </list>
/// </para>
/// </summary>
public sealed partial class SubmittalsService : ISubmittalsService
{
    private readonly ISubmittalRepository _repository;
    private readonly SubmittalNumberGenerator _numberGenerator;
    private readonly IProjectQueryService _projects;
    private readonly ISpecSectionQueryService _specSections;
    private readonly ICompanyQueryService _companies;
    private readonly IUserQueryService _users;
    private readonly IFileStorageService _fileStorage;
    private readonly IFileUploadValidator _fileUploadValidator;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<SubmittalsService> _logger;

    public SubmittalsService(
        ISubmittalRepository repository,
        SubmittalNumberGenerator numberGenerator,
        IProjectQueryService projects,
        ISpecSectionQueryService specSections,
        ICompanyQueryService companies,
        IUserQueryService users,
        IFileStorageService fileStorage,
        IFileUploadValidator fileUploadValidator,
        IUnitOfWork uow,
        IClock clock,
        ICurrentUserService currentUser,
        ILogger<SubmittalsService> logger)
    {
        _repository = repository;
        _numberGenerator = numberGenerator;
        _projects = projects;
        _specSections = specSections;
        _companies = companies;
        _users = users;
        _fileStorage = fileStorage;
        _fileUploadValidator = fileUploadValidator;
        _uow = uow;
        _clock = clock;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Shared helpers ──────────────────────────────────────────────

    private async Task<Submittal> LoadSubmittalAsync(Guid submittalId, CancellationToken ct)
        => await _repository.GetByIdAsync(submittalId, ct)
            ?? throw new NotFoundException(nameof(Submittal), submittalId);

    private async Task<ProjectDetailsDto> LoadProjectAsync(Guid projectId, CancellationToken ct)
        => await _projects.GetByIdAsync(projectId, ct)
            ?? throw new NotFoundException(nameof(Domain.Projects.Entities.Project), projectId);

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
        if (!await _projects.IsMemberAsync(projectId, actorId, ct))
            throw new AuthorizationException(
                "You must be a member of the project to perform this operation.");
        return actorId;
    }
}