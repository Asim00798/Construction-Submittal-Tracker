using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Projects.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Shared.Files.Doubles;
using SubmittalTracker.Tests.Application.SpecSections.Doubles;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Submittals.Unit;

public sealed class AcknowledgeTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;

    public AcknowledgeTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository, TestServiceFactory.NumberGenerator(_repository),
            _projects, new FakeSpecSectionQueryService(), new FakeCompanyQueryService(),
            new FakeUserQueryService(), new FakeFileStorage(), new FakeFileUploadValidator(),
            new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task Acknowledge_BySubmitter_TransitionsToClosed()
    {
        var test = TestData.ApprovedAsNoted();
        _repository.Seed(test.Submittal);
        _projects.Seed(new ProjectDetailsDto { ProjectId = test.Submittal.ProjectId, Status = ProjectStatus.Active });
        _projects.SeedMembership(test.Submittal.ProjectId, test.SubmitterId);
        _currentUser.SignIn(test.SubmitterId, UserRole.Submitter);

        await _service.AcknowledgeAsync(test.Submittal.Id, "noted");

        test.Submittal.Status.Should().Be(SubmittalStatus.Closed);
    }
}