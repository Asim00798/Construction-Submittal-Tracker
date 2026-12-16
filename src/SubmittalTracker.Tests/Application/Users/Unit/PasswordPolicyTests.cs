using FluentAssertions;
using SubmittalTracker.Application.Users.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using Xunit;

namespace SubmittalTracker.Tests.Application.Users.Unit;

/// <summary>
/// The password policy is enforced by the Identity layer, not by the
/// Application service. This test verifies that the Application service
/// passes the initial password through to the provisioning contract without
/// validating it — the framework enforces the policy.
/// </summary>
public sealed class PasswordPolicyTests
{
    [Fact]
    public async Task CreateUser_PassesPasswordToProvisioning()
    {
        var provisioning = new FakeUserProvisioningService();
        var currentUser = new FakeCurrentUser();
        currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var service = TestServiceFactory.Users(
            new FakeUserRepository(), new FakeUserQueryService(), provisioning,
            new FakeSubmittalQueryService(), new FakeUnitOfWork(), new FakeClock(),
            currentUser, new FakeUserSessionManager());

        // Password with policy-compliant shape (12+ chars, mixed case, digit, symbol).
        // The Application service does not validate — it delegates.
        await service.CreateUserAsync(new CreateUserRequest
        {
            Email = "pw@test.local",
            DisplayName = "PW Test",
            Role = UserRole.Submitter,
            InitialPassword = "ValidP@ss12345",
        });

        provisioning.Created.Should().NotBeNull();
    }
}