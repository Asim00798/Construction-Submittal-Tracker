using FluentAssertions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Users.Unit;

public sealed class ReactivateUserTests
{
    private readonly FakeUserRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Users.Services.UsersService _service;

    public ReactivateUserTests()
    {
        _service = TestServiceFactory.Users(
            _repository, new FakeUserQueryService(), new FakeUserProvisioningService(),
            new FakeSubmittalQueryService(), new FakeUnitOfWork(), new FakeClock(),
            _currentUser, new FakeUserSessionManager());
    }

    [Fact]
    public async Task Reactivate_DeactivatedUser_TransitionsToActive()
    {
        var user = TestData.NewSubmitter();
        user.Deactivate(DateTimeOffset.UtcNow);
        _repository.Seed(user);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        await _service.ReactivateAsync(user.Id);

        user.Status.Should().Be(UserStatus.Active);
        user.DeactivatedAt.Should().BeNull();
    }
}