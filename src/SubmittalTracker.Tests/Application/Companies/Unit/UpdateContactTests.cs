using FluentAssertions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Companies.Unit;

public sealed class UpdateContactTests
{
    private readonly FakeCompanyRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Companies.Services.CompaniesService _service;

    public UpdateContactTests()
    {
        _service = TestServiceFactory.Companies(
            _repository, new FakeSubmittalQueryService(),
            new FakeUnitOfWork(), _currentUser);
    }

    [Fact]
    public async Task UpdateContact_WithAllFields_Succeeds()
    {
        var company = TestData.NewCompany();
        _repository.Seed(company);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        await _service.UpdateContactAsync(company.Id, "John", "555-1234", "john@test.com", "notes");

        company.Contact.Should().NotBeNull();
        company.Contact!.Name.Should().Be("John");
    }

    [Fact]
    public async Task UpdateContact_WithAllNullFields_ClearsContact()
    {
        var company = TestData.NewCompany();
        company.UpdateContact("Old", "555-9999", "old@test.com", null);
        _repository.Seed(company);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        await _service.UpdateContactAsync(company.Id, null, null, null, null);

        company.Contact.Should().BeNull("no contact fields provided means contact is cleared");
    }
}