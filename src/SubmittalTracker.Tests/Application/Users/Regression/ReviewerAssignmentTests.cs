using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Users.Regression;

/// <summary>
/// CROSS-008 regression. A user who is currently assigned as reviewer on any
/// UnderReview submittal cannot be deactivated — deactivation would leave the
/// submittal stranded without a reviewer. The other submittals the reviewer
/// previously reviewed (already decided) are unrelated and must not block
/// deactivation.
/// </summary>
public sealed class ReviewerAssignmentTests
{
    [Fact]
    public async Task Deactivate_ReviewerWithActiveAssignment_Throws()
    {
        var user = TestData.NewReviewer();
        var submittals = new FakeSubmittalQueryService();
        submittals.SeedAssignedReviewer(user.Id);
        var repository = new FakeUserRepository();
        repository.Seed(user);
        var currentUser = new FakeCurrentUser();
        currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var service = TestServiceFactory.Users(
            repository, new FakeUserQueryService(), new FakeUserProvisioningService(),
            submittals, new FakeUnitOfWork(), new FakeClock(),
            currentUser, new FakeUserSessionManager());

        var act = () => service.DeactivateAsync(user.Id);

        await act.Should().ThrowAsync<SubmittalTracker.Domain.Shared.Exceptions.InvariantViolationException>()
            .WithMessage("*UnderReview*");
    }
}