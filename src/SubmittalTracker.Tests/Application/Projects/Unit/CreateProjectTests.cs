using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Projects.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.SpecSections.Doubles;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using Xunit;

namespace SubmittalTracker.Tests.Application.Projects.Unit;

public sealed class CreateProjectTests
{
    private readonly FakeProjectRepository _repository = new();
    private readonly FakeProjectQueryService _query = new();
    private readonly FakeSubmittalQueryService _submittals = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Projects.Services.ProjectsService _service;

    public CreateProjectTests()
    {
        _service = TestServiceFactory.Projects(
            _repository, _query, new FakeSpecSectionQueryService(), _submittals,
            new FakeUserQueryService(), _uow, _clock, _currentUser);
    }

    [Fact]
    public async Task CreateProject_AsProjectManager_Succeeds()
    {
        _currentUser.SignIn(Guid.NewGuid(), UserRole.ProjectManager);

        var result = await _service.CreateProjectAsync(new CreateProjectRequest
        {
            Number = "P-001",
            Name = "Test Project",
            DefaultReviewPeriodDays = 14,
        });

        result.ProjectId.Should().NotBeEmpty();
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task CreateProject_AsSubmitter_Throws()
    {
        _currentUser.SignIn(Guid.NewGuid(), UserRole.Submitter);

        var act = () => _service.CreateProjectAsync(new CreateProjectRequest
        {
            Number = "P-002",
            Name = "Test",
            DefaultReviewPeriodDays = 14,
        });

        await act.Should().ThrowAsync<SubmittalTracker.Application.Shared.Exceptions.AuthorizationException>();
    }
}