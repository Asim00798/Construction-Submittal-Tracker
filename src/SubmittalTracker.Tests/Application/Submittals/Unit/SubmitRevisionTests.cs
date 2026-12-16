using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Files.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Shared.ValueObjects;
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

public sealed class SubmitRevisionTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeFileStorage _fileStorage = new();
    private readonly FakeClock _clock = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;
    private readonly FakeProjectQueryService _projects = new();

    public SubmitRevisionTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository, TestServiceFactory.NumberGenerator(_repository),
            _projects, new FakeSpecSectionQueryService(), new FakeCompanyQueryService(),
            new FakeUserQueryService(), _fileStorage, new FakeFileUploadValidator(),
            new FakeUnitOfWork(), _clock, _currentUser);
    }

    [Fact]
    public async Task SubmitInitial_WithDocuments_Succeeds()
    {
        var test = TestData.Draft();
        var project = new ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = ProjectStatus.Active,
            DefaultReviewPeriodDays = 14,
        };
        _projects.Seed(project);
        _projects.SeedMembership(project.ProjectId, test.SubmitterId);
        test.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));
        _repository.Seed(test.Submittal);
        _currentUser.SignIn(test.SubmitterId, UserRole.Submitter);

        var result = await _service.SubmitInitialRevisionAsync(test.Submittal.Id);

        result.ReturnByDate.Should().Be(_clock.Today.AddDays(14));
        test.Submittal.Status.Should().Be(SubmittalStatus.Submitted);
    }

    [Fact]
    public async Task SubmitNewRevision_WithDocuments_TransitionsToSubmitted()
    {
        var test = TestData.RevisionRequired();
        var project = new ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = ProjectStatus.Active,
            DefaultReviewPeriodDays = 14,
        };
        _projects.Seed(project);
        _projects.SeedMembership(project.ProjectId, test.SubmitterId);
        _repository.Seed(test.Submittal);
        _currentUser.SignIn(test.SubmitterId, UserRole.Submitter);

        var docStream = new MemoryStream(new byte[] { 1, 2, 3 });
        var uploads = new List<FileUpload>
        {
            new(docStream, "test.pdf", "application/pdf"),
        };

        var result = await _service.SubmitNewRevisionAsync(test.Submittal.Id, uploads);

        test.Submittal.Status.Should().Be(SubmittalStatus.Submitted);
        test.Submittal.Revisions.Should().HaveCount(2);
    }
}