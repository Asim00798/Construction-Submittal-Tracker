using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Users.Unit;

public sealed class CreateUserTests
{
    private readonly FakeUserRepository _repository = new();
    private readonly FakeUserProvisioningService _provisioning = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Users.Services.UsersService _service;

    public CreateUserTests()
    {
        _service = TestServiceFactory.Users(
            _repository, new FakeUserQueryService(), _provisioning,
            new FakeSubmittalQueryService(), new FakeUnitOfWork(), new FakeClock(),
            _currentUser, new FakeUserSessionManager());
    }

    [Fact]
    public async Task CreateUser_AsAdmin_Succeeds()
    {
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var result = await _service.CreateUserAsync(new CreateUserRequest
        {
            Email = "new@test.local",
            DisplayName = "New User",
            Role = UserRole.Submitter,
            InitialPassword = "InitialP@ss1234",
        });

        result.UserId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_Throws()
    {
        var existing = TestData.NewSubmitter();
        _repository.Seed(existing);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var act = () => _service.CreateUserAsync(new CreateUserRequest
        {
            Email = existing.Email.Value,
            DisplayName = "Dup",
            Role = UserRole.Submitter,
            InitialPassword = "InitialP@ss1234",
        });

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CreateUser_EmptyPassword_Throws()
    {
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var act = () => _service.CreateUserAsync(new CreateUserRequest
        {
            Email = "new@test.local",
            DisplayName = "New",
            Role = UserRole.Submitter,
            InitialPassword = "",
        });

        await act.Should().ThrowAsync<SubmittalTracker.Domain.Shared.Exceptions.InvariantViolationException>();
    }
}