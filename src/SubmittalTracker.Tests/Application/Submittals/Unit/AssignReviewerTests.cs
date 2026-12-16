using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Users.Dtos;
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

public sealed class AssignReviewerTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeUserQueryService _users = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;

    public AssignReviewerTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository, TestServiceFactory.NumberGenerator(_repository),
            _projects, new FakeSpecSectionQueryService(), new FakeCompanyQueryService(),
            _users, new FakeFileStorage(), new FakeFileUploadValidator(),
            new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task AssignReviewer_ValidTechnicalReviewer_Succeeds()
    {
        var test = TestData.Submitted();
        var reviewerId = Guid.NewGuid();
        _repository.Seed(test.Submittal);
        _projects.Seed(new ProjectDetailsDto { ProjectId = test.Submittal.ProjectId, Status = ProjectStatus.Active });
        _projects.SeedMembership(test.Submittal.ProjectId, test.PmId);
        _projects.SeedMembership(test.Submittal.ProjectId, reviewerId);
        _users.Seed(new UserDetailsDto { UserId = reviewerId, Role = UserRole.TechnicalReviewer, Status = UserStatus.Active });
        _currentUser.SignIn(test.PmId, UserRole.ProjectManager);

        await _service.AssignReviewerAsync(test.Submittal.Id, reviewerId);

        test.Submittal.Status.Should().Be(SubmittalStatus.UnderReview);
    }

    [Fact]
    public async Task AssignReviewer_NonMember_Throws()
    {
        var test = TestData.Submitted();
        var reviewerId = Guid.NewGuid();
        _repository.Seed(test.Submittal);
        _projects.Seed(new ProjectDetailsDto { ProjectId = test.Submittal.ProjectId, Status = ProjectStatus.Active });
        _projects.SeedMembership(test.Submittal.ProjectId, test.PmId);
        _users.Seed(new UserDetailsDto { UserId = reviewerId, Role = UserRole.TechnicalReviewer, Status = UserStatus.Active });
        _currentUser.SignIn(test.PmId, UserRole.ProjectManager);

        var act = () => _service.AssignReviewerAsync(test.Submittal.Id, reviewerId);

        await act.Should().ThrowAsync<SubmittalTracker.Domain.Shared.Exceptions.InvariantViolationException>();
    }

    [Fact]
    public async Task AssignReviewer_WrongRole_Throws()
    {
        var test = TestData.Submitted();
        var submitterId = Guid.NewGuid();
        _repository.Seed(test.Submittal);
        _projects.Seed(new ProjectDetailsDto { ProjectId = test.Submittal.ProjectId, Status = ProjectStatus.Active });
        _projects.SeedMembership(test.Submittal.ProjectId, test.PmId);
        _projects.SeedMembership(test.Submittal.ProjectId, submitterId);
        _users.Seed(new UserDetailsDto { UserId = submitterId, Role = UserRole.Submitter, Status = UserStatus.Active });
        _currentUser.SignIn(test.PmId, UserRole.ProjectManager);

        var act = () => _service.AssignReviewerAsync(test.Submittal.Id, submitterId);

        await act.Should().ThrowAsync<SubmittalTracker.Domain.Shared.Exceptions.InvariantViolationException>();
    }
}