using FluentAssertions;
using SubmittalTracker.Application.Companies.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using Xunit;

namespace SubmittalTracker.Tests.Application.Companies.Unit;

public sealed class CreateCompanyTests
{
    private readonly FakeCompanyRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Companies.Services.CompaniesService _service;

    public CreateCompanyTests()
    {
        _service = TestServiceFactory.Companies(
            _repository, new FakeSubmittalQueryService(),
            new FakeUnitOfWork(), _currentUser);
    }

    [Fact]
    public async Task CreateCompany_AsAdmin_Succeeds()
    {
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var result = await _service.CreateCompanyAsync(new CreateCompanyRequest
        {
            Name = "Acme",
            Type = CompanyType.Subcontractor,
        });

        result.CompanyId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateCompany_AsSubmitter_Throws()
    {
        _currentUser.SignIn(Guid.NewGuid(), UserRole.Submitter);

        var act = () => _service.CreateCompanyAsync(new CreateCompanyRequest
        {
            Name = "Acme",
            Type = CompanyType.Subcontractor,
        });

        await act.Should().ThrowAsync<SubmittalTracker.Application.Shared.Exceptions.AuthorizationException>();
    }
}