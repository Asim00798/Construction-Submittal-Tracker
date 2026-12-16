using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Dtos;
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

namespace SubmittalTracker.Tests.Application.Submittals.Regression;

/// <summary>
/// Regression tests for CROSS-010 on the 8 SubmittalsService methods that had
/// no membership check. A removed member retained the ability to act on
/// submittals in a project they no longer belonged to.
/// </summary>
public sealed class MembershipAuthorizationTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;

    public MembershipAuthorizationTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository, TestServiceFactory.NumberGenerator(_repository),
            _projects, new FakeSpecSectionQueryService(), new FakeCompanyQueryService(),
            new FakeUserQueryService(), new FakeFileStorage(), new FakeFileUploadValidator(),
            new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task SubmitInitial_NonMember_Throws()
    {
        var test = TestData.Draft();
        test.Submittal.AddDocument(SubmittalTracker.Domain.Shared.ValueObjects.FileReference.Create(Guid.NewGuid()));
        _repository.Seed(test.Submittal);
        _projects.Seed(new SubmittalTracker.Application.Projects.Dtos.ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = SubmittalTracker.Domain.Projects.Enums.ProjectStatus.Active,
            DefaultReviewPeriodDays = 14,
        });
        _currentUser.SignIn(test.SubmitterId, UserRole.Submitter);

        var act = () => _service.SubmitInitialRevisionAsync(test.Submittal.Id);

        await act.Should().ThrowAsync<AuthorizationException>();
    }

    [Fact]
    public async Task Acknowledge_NonMember_Throws()
    {
        var test = TestData.ApprovedAsNoted();
        _repository.Seed(test.Submittal);
        _projects.Seed(new SubmittalTracker.Application.Projects.Dtos.ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = SubmittalTracker.Domain.Projects.Enums.ProjectStatus.Active,
        });
        _currentUser.SignIn(test.SubmitterId, UserRole.Submitter);

        var act = () => _service.AcknowledgeAsync(test.Submittal.Id, "noted");

        await act.Should().ThrowAsync<AuthorizationException>();
    }

    [Fact]
    public async Task RecordDecision_NonMember_Throws()
    {
        var test = TestData.UnderReview();
        _repository.Seed(test.Submittal);
        _projects.Seed(new SubmittalTracker.Application.Projects.Dtos.ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = SubmittalTracker.Domain.Projects.Enums.ProjectStatus.Active,
        });
        _currentUser.SignIn(test.ReviewerId, UserRole.TechnicalReviewer);

        var act = () => _service.RecordDecisionAsync(test.Submittal.Id, ReviewDecision.Approved, null);

        await act.Should().ThrowAsync<AuthorizationException>();
    }
}