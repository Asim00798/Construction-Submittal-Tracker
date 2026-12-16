using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Projects.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.SpecSections.Doubles;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using Xunit;

namespace SubmittalTracker.Tests.Application.Projects.Regression;

/// <summary>
/// Regression: before this fix, a PM could create a project but was not
/// added as a member — locking them out of every subsequent PM operation on
/// their own project. The Application service must auto-membership the
/// creator in the same transaction.
/// </summary>
public sealed class AutoMembershipTests
{
    [Fact]
    public async Task CreateProject_AddsCreatorAsMember()
    {
        var repository = new FakeProjectRepository();
        var query = new FakeProjectQueryService();
        var currentUser = new FakeCurrentUser();
        var pmId = Guid.NewGuid();
        currentUser.SignIn(pmId, UserRole.ProjectManager);

        var service = TestServiceFactory.Projects(
            repository, query, new FakeSpecSectionQueryService(), new FakeSubmittalQueryService(),
            new FakeUserQueryService(), new FakeUnitOfWork(), new FakeClock(), currentUser);

        var result = await service.CreateProjectAsync(new CreateProjectRequest
        {
            Number = "P-AUTO-001",
            Name = "Auto-membership test",
            DefaultReviewPeriodDays = 14,
        });

        var created = await repository.GetByIdAsync(result.ProjectId);

        created.Should().NotBeNull();
        created!.Memberships.Should().Contain(m => m.UserId == pmId,
            "the creator must be a member — otherwise every subsequent PM operation on this project fails authorization");
    }
}