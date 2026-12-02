using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Shared.Contracts;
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
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<SpecSectionsService> _logger;

    public SpecSectionsService(
        ISpecSectionRepository repository,
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        ILogger<SpecSectionsService> logger)
    {
        _repository = repository;
        _uow = uow;
        _currentUser = currentUser;
        _logger = logger;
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

    private void EnsureInRole(UserRole required)
    {
        var role = _currentUser.Role;
        if (role != required)
            throw new AuthorizationException(
                $"Operation requires role '{required}'; current role is '{role?.ToString() ?? "none"}'.");
    }
}