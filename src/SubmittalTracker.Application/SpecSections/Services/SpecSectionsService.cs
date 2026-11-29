using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.SpecSections.Services;

public sealed class SpecSectionsService : ISpecSectionsService
{
    private readonly ISpecSectionRepository _repository;
    private readonly ISpecSectionQueryService _query;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<SpecSectionsService> _logger;

    public SpecSectionsService(
        ISpecSectionRepository repository,
        ISpecSectionQueryService query,
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        ILogger<SpecSectionsService> logger)
    {
        _repository = repository;
        _query = query;
        _uow = uow;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<PagedResult<SpecSectionListItemDto>> ListAsync(
        SpecSectionListFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        EnsureAuthenticated();
        return await _query.ListAsync(filter, page, pageSize, ct);
    }

    public async Task<SpecSectionDetailsDto?> GetByIdAsync(Guid specSectionId, CancellationToken ct = default)
    {
        EnsureAuthenticated();
        return await _query.GetByIdAsync(specSectionId, ct);
    }

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetActiveAsync(CancellationToken ct = default)
    {
        EnsureAuthenticated();
        return await _query.GetActiveAsync(ct);
    }

    public async Task<IReadOnlyList<SpecSectionListItemDto>> GetForProjectAsync(
        Guid projectId, CancellationToken ct = default)
    {
        EnsureAuthenticated();
        return await _query.GetForProjectAsync(projectId, ct);
    }

    public async Task<CreateSpecSectionResult> CreateAsync(
    CreateSpecSectionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureInRole(UserRole.SystemAdministrator);

        return await _uow.ExecuteInTransactionAsync(innerCt =>
        {
            var code = SpecSectionCode.Create(request.Code);
            var spec = SpecSection.Create(code, request.Title);

            _repository.Add(spec);

            _logger.LogInformation(
                "SpecSection {SpecSectionId} ({Code}) created by {ActorUserId}",
                spec.Id, code.Code, _currentUser.UserId);

            return Task.FromResult(new CreateSpecSectionResult { SpecSectionId = spec.Id });
        }, ct);
    }

    public async Task RenameAsync(Guid specSectionId, string newTitle, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var spec = await _repository.GetByIdAsync(specSectionId, innerCt)
                ?? throw new NotFoundException(nameof(SpecSection), specSectionId);

            spec.Rename(newTitle);

            _logger.LogInformation(
                "SpecSection {SpecSectionId} renamed by {ActorUserId}",
                specSectionId, _currentUser.UserId);
            return true;
        }, ct);
    }

    public async Task ArchiveAsync(Guid specSectionId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var spec = await _repository.GetByIdAsync(specSectionId, innerCt)
                ?? throw new NotFoundException(nameof(SpecSection), specSectionId);

            spec.Archive();

            _logger.LogInformation(
                "SpecSection {SpecSectionId} archived by {ActorUserId}",
                specSectionId, _currentUser.UserId);
            return true;
        }, ct);
    }

    public async Task ReactivateAsync(Guid specSectionId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var spec = await _repository.GetByIdAsync(specSectionId, innerCt)
                ?? throw new NotFoundException(nameof(SpecSection), specSectionId);

            spec.Reactivate();

            _logger.LogInformation(
                "SpecSection {SpecSectionId} reactivated by {ActorUserId}",
                specSectionId, _currentUser.UserId);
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