using FluentAssertions;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Companies.Unit;

public sealed class ReactivateCompanyTests
{
    private readonly FakeCompanyRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Companies.Services.CompaniesService _service;

    public ReactivateCompanyTests()
    {
        _service = TestServiceFactory.Companies(
            _repository, new FakeSubmittalQueryService(),
            new FakeUnitOfWork(), _currentUser);
    }

    [Fact]
    public async Task Reactivate_FromArchived_TransitionsToActive()
    {
        var company = TestData.NewCompany();
        company.Archive();
        _repository.Seed(company);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        await _service.ReactivateAsync(company.Id);

        company.Status.Should().Be(CompanyStatus.Active);
    }
}