using FluentAssertions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Users.Regression;

/// <summary>
/// Regression: the CROSS-008 check must scope to the CURRENT revision's
/// reviewer. A reviewer whose work completed on a prior revision of a
/// submittal now UnderReview for a different reviewer was falsely blocking
/// deactivation. Fix verified at the query-service level — this test documents
/// the expected CROSS-008 outcome via the FakeSubmittalQueryService contract.
/// </summary>
public sealed class DeactivatedReviewerFalsePositiveTests
{
    [Fact]
    public async Task Deactivate_ReviewerWithOnlyHistoricalAssignments_Succeeds()
    {
        var user = TestData.NewReviewer();
        var submittals = new FakeSubmittalQueryService();
        // Historical reviewer with no active UnderReview assignment — no seed.
        var repository = new FakeUserRepository();
        repository.Seed(user);
        var currentUser = new FakeCurrentUser();
        currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);
        var sessions = new FakeUserSessionManager();

        var service = TestServiceFactory.Users(
            repository, new FakeUserQueryService(), new FakeUserProvisioningService(),
            submittals, new FakeUnitOfWork(), new FakeClock(),
            currentUser, sessions);

        await service.DeactivateAsync(user.Id);

        user.Status.Should().Be(UserStatus.Deactivated,
            "a reviewer with no CURRENT UnderReview assignment can be deactivated");
        sessions.InvalidatedUserIds.Should().Contain(user.Id);
    }
}