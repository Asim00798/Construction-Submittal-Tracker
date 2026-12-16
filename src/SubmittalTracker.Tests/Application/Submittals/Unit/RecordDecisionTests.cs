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

public sealed class RecordDecisionTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;

    public RecordDecisionTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository, TestServiceFactory.NumberGenerator(_repository),
            _projects, new FakeSpecSectionQueryService(), new FakeCompanyQueryService(),
            new FakeUserQueryService(), new FakeFileStorage(), new FakeFileUploadValidator(),
            new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Theory]
    [InlineData(ReviewDecision.Approved, SubmittalStatus.Approved, null)]
    [InlineData(ReviewDecision.ApprovedAsNoted, SubmittalStatus.AwaitingAcknowledgement, null)]
    [InlineData(ReviewDecision.ReviseAndResubmit, SubmittalStatus.RevisionRequired, "fix")]
    [InlineData(ReviewDecision.Rejected, SubmittalStatus.Rejected, "wrong")]
    public async Task RecordDecision_ByAssignedReviewer_Transitions(
        ReviewDecision decision, SubmittalStatus expected, string? comments)
    {
        var test = TestData.UnderReview();
        _repository.Seed(test.Submittal);
        _projects.Seed(new ProjectDetailsDto { ProjectId = test.Submittal.ProjectId, Status = ProjectStatus.Active });
        _projects.SeedMembership(test.Submittal.ProjectId, test.ReviewerId);
        _currentUser.SignIn(test.ReviewerId, UserRole.TechnicalReviewer);

        await _service.RecordDecisionAsync(test.Submittal.Id, decision, comments);

        test.Submittal.Status.Should().Be(expected);
    }
}