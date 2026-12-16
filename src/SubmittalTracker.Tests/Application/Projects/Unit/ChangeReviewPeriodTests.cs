using FluentAssertions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Projects.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.SpecSections.Doubles;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Projects.Unit;

public sealed class ChangeReviewPeriodTests
{
    private readonly FakeProjectRepository _repository = new();
    private readonly FakeProjectQueryService _query = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Projects.Services.ProjectsService _service;

    public ChangeReviewPeriodTests()
    {
        _service = TestServiceFactory.Projects(
            _repository, _query, new FakeSpecSectionQueryService(), new FakeSubmittalQueryService(),
            new FakeUserQueryService(), new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task ChangeReviewPeriod_UpdatesProjectDefault()
    {
        var project = TestData.NewProject(reviewPeriodDays: 14);
        var pmId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        await _service.ChangeReviewPeriodAsync(project.Id, 21);

        project.DefaultReviewPeriodDays.Should().Be(21);
    }
}