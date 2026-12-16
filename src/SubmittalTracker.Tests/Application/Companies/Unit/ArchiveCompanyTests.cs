using FluentAssertions;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Companies.Unit;

public sealed class ArchiveCompanyTests
{
    private readonly FakeCompanyRepository _repository = new();
    private readonly FakeSubmittalQueryService _submittals = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Companies.Services.CompaniesService _service;

    public ArchiveCompanyTests()
    {
        _service = TestServiceFactory.Companies(
            _repository, _submittals, new FakeUnitOfWork(), _currentUser);
    }

    [Fact]
    public async Task ArchiveCompany_WithNoSubmittals_Succeeds()
    {
        var company = TestData.NewCompany();
        _repository.Seed(company);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        await _service.ArchiveAsync(company.Id);

        company.Status.Should().Be(CompanyStatus.Archived);
    }

    [Fact]
    public async Task ArchiveCompany_WithNonTerminalSubmittal_Throws()
    {
        var company = TestData.NewCompany();
        _repository.Seed(company);
        _submittals.SeedNonTerminalForCompany(company.Id);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var act = () => _service.ArchiveAsync(company.Id);

        await act.Should().ThrowAsync<InvariantViolationException>();
    }
}