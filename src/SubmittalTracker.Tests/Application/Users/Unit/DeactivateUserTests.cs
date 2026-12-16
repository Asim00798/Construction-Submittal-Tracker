using FluentAssertions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Users.Unit;

public sealed class DeactivateUserTests
{
    private readonly FakeUserRepository _repository = new();
    private readonly FakeSubmittalQueryService _submittals = new();
    private readonly FakeUserSessionManager _sessions = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Users.Services.UsersService _service;

    public DeactivateUserTests()
    {
        _service = TestServiceFactory.Users(
            _repository, new FakeUserQueryService(), new FakeUserProvisioningService(),
            _submittals, new FakeUnitOfWork(), new FakeClock(),
            _currentUser, _sessions);
    }

    [Fact]
    public async Task Deactivate_ActiveUser_SucceedsAndInvalidatesSessions()
    {
        var user = TestData.NewSubmitter();
        _repository.Seed(user);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        await _service.DeactivateAsync(user.Id);

        user.Status.Should().Be(UserStatus.Deactivated);
        _sessions.InvalidatedUserIds.Should().Contain(user.Id,
            "deactivation must invalidate active sessions so the next request fails validation");
    }

    [Fact]
    public async Task Deactivate_WhenSessionInvalidationFails_DoesNotRollbackDeactivation()
    {
        var user = TestData.NewSubmitter();
        _repository.Seed(user);
        _currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);
        _sessions.ThrowOnInvalidate = new InvalidOperationException("Identity unavailable");

        await _service.DeactivateAsync(user.Id);

        user.Status.Should().Be(UserStatus.Deactivated,
            "session invalidation runs outside the transaction — a failure there must not undo the deactivation");
    }
}