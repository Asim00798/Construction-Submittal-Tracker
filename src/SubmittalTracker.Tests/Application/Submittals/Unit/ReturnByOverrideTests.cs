using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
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

public sealed class ReturnByOverrideTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;

    public ReturnByOverrideTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository, TestServiceFactory.NumberGenerator(_repository),
            _projects, new FakeSpecSectionQueryService(), new FakeCompanyQueryService(),
            new FakeUserQueryService(), new FakeFileStorage(), new FakeFileUploadValidator(),
            new FakeUnitOfWork(), _clock, _currentUser);
    }

    [Fact]
    public async Task OverrideReturnBy_FromUnderReview_Succeeds()
    {
        var test = TestData.UnderReview();
        _repository.Seed(test.Submittal);
        _projects.Seed(new ProjectDetailsDto { ProjectId = test.Submittal.ProjectId, Status = ProjectStatus.Active });
        _projects.SeedMembership(test.Submittal.ProjectId, test.PmId);
        _currentUser.SignIn(test.PmId, UserRole.ProjectManager);
        var newDate = _clock.Today.AddDays(30);

        await _service.OverrideReturnByDateAsync(test.Submittal.Id, newDate, "extension");

        test.Submittal.CurrentRevision.ReturnByDate.Should().Be(newDate);
    }
}