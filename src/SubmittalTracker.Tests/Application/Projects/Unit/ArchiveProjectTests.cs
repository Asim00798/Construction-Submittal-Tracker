using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Shared.Exceptions;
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

public sealed class ArchiveProjectTests
{
    private readonly FakeProjectRepository _repository = new();
    private readonly FakeProjectQueryService _query = new();
    private readonly FakeSubmittalQueryService _submittals = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Projects.Services.ProjectsService _service;

    public ArchiveProjectTests()
    {
        _service = TestServiceFactory.Projects(
            _repository, _query, new FakeSpecSectionQueryService(), _submittals,
            new FakeUserQueryService(), _uow, new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task Archive_WithNoSubmittals_Succeeds()
    {
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        await _service.ArchiveAsync(project.Id);

        project.Status.Should().Be(ProjectStatus.Archived);
    }

    [Fact]
    public async Task Archive_WithNonTerminalSubmittals_Throws()
    {
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _submittals.SeedNonTerminalForProject(project.Id);
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        var act = () => _service.ArchiveAsync(project.Id);

        await act.Should().ThrowAsync<InvariantViolationException>()
            .WithMessage("*non-terminal*");
    }
}