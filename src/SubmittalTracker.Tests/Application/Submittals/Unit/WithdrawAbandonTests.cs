using FluentAssertions;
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

public sealed class WithdrawAbandonTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;

    public WithdrawAbandonTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository, TestServiceFactory.NumberGenerator(_repository),
            _projects, new FakeSpecSectionQueryService(), new FakeCompanyQueryService(),
            new FakeUserQueryService(), new FakeFileStorage(), new FakeFileUploadValidator(),
            new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task Withdraw_FromDraft_TransitionsToWithdrawn()
    {
        var test = TestData.Draft();
        _repository.Seed(test.Submittal);
        _projects.Seed(new SubmittalTracker.Application.Projects.Dtos.ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = SubmittalTracker.Domain.Projects.Enums.ProjectStatus.Active,
        });
        _projects.SeedMembership(test.Submittal.ProjectId, test.SubmitterId);
        _currentUser.SignIn(test.SubmitterId, UserRole.Submitter);

        await _service.WithdrawAsync(test.Submittal.Id, "scope change");

        test.Submittal.Status.Should().Be(SubmittalStatus.Withdrawn);
    }

    [Fact]
    public async Task Abandon_FromRevisionRequired_TransitionsToAbandoned()
    {
        var test = TestData.RevisionRequired();
        _repository.Seed(test.Submittal);
        _projects.Seed(new SubmittalTracker.Application.Projects.Dtos.ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = SubmittalTracker.Domain.Projects.Enums.ProjectStatus.Active,
        });
        _projects.SeedMembership(test.Submittal.ProjectId, test.SubmitterId);
        _currentUser.SignIn(test.SubmitterId, UserRole.Submitter);

        await _service.AbandonAsync(test.Submittal.Id, "not proceeding");

        test.Submittal.Status.Should().Be(SubmittalStatus.Abandoned);
    }
}