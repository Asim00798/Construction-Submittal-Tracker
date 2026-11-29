using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Companies.Services;

public sealed class CompaniesService : ICompaniesService
{
    private readonly ICompanyRepository _repository;
    private readonly ICompanyQueryService _query;
    private readonly ISubmittalQueryService _submittals;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<CompaniesService> _logger;

    public CompaniesService(
        ICompanyRepository repository,
        ICompanyQueryService query,
        ISubmittalQueryService submittals,
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        ILogger<CompaniesService> logger)
    {
        _repository = repository;
        _query = query;
        _submittals = submittals;
        _uow = uow;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<CreateCompanyResult> CreateCompanyAsync(
    CreateCompanyRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureInRole(UserRole.SystemAdministrator);

        return await _uow.ExecuteInTransactionAsync(innerCt =>
        {
            var company = ResponsibleCompany.Create(request.Name, request.Type);

            if (!string.IsNullOrWhiteSpace(request.ContactName)
                || !string.IsNullOrWhiteSpace(request.ContactPhone)
                || !string.IsNullOrWhiteSpace(request.ContactEmail)
                || !string.IsNullOrWhiteSpace(request.Notes))
            {
                company.UpdateContact(
                    request.ContactName, request.ContactPhone, request.ContactEmail, request.Notes);
            }

            _repository.Add(company);

            _logger.LogInformation(
                "Company {CompanyId} ({Name}) created by {ActorUserId}",
                company.Id, company.Name, _currentUser.UserId);

            return Task.FromResult(new CreateCompanyResult { CompanyId = company.Id });
        }, ct);
    }

    public async Task UpdateContactAsync(
        Guid companyId, string? name, string? phone, string? email, string? notes,
        CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var company = await _repository.GetByIdAsync(companyId, innerCt)
                ?? throw new NotFoundException(nameof(ResponsibleCompany), companyId);

            company.UpdateContact(name, phone, email, notes);

            _logger.LogInformation(
                "Company {CompanyId} contact updated by {ActorUserId}",
                companyId, _currentUser.UserId);
            return true;
        }, ct);
    }

    public async Task ArchiveAsync(Guid companyId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var company = await _repository.GetByIdAsync(companyId, innerCt)
                ?? throw new NotFoundException(nameof(ResponsibleCompany), companyId);

            // CROSS-007
            if (await _submittals.HasActiveSubmittalsForCompanyAsync(companyId, innerCt))
                throw new InvariantViolationException(
                    "Cannot archive a company referenced by any active submittal.");

            company.Archive();

            _logger.LogInformation(
                "Company {CompanyId} archived by {ActorUserId}",
                companyId, _currentUser.UserId);
            return true;
        }, ct);
    }

    public async Task ReactivateAsync(Guid companyId, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.SystemAdministrator);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var company = await _repository.GetByIdAsync(companyId, innerCt)
                ?? throw new NotFoundException(nameof(ResponsibleCompany), companyId);

            company.Reactivate();

            _logger.LogInformation(
                "Company {CompanyId} reactivated by {ActorUserId}",
                companyId, _currentUser.UserId);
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