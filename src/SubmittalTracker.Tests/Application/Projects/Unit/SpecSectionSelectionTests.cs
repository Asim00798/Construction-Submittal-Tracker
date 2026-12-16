using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.SpecSections.Dtos;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.SpecSections.Enums;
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

public sealed class SpecSectionSelectionTests
{
    private readonly FakeProjectRepository _repository = new();
    private readonly FakeProjectQueryService _query = new();
    private readonly FakeSpecSectionQueryService _specSections = new();
    private readonly FakeSubmittalQueryService _submittals = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Projects.Services.ProjectsService _service;

    public SpecSectionSelectionTests()
    {
        _service = TestServiceFactory.Projects(
            _repository, _query, _specSections, _submittals,
            new FakeUserQueryService(), new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task SelectSpecSection_ActiveSection_Succeeds()
    {
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        var specId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _specSections.Seed(new SpecSectionDetailsDto
        {
            SpecSectionId = specId,
            Status = SpecSectionStatus.Active,
        });
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        await _service.SelectSpecSectionAsync(project.Id, specId);

        project.SpecSections.Should().Contain(s => s.SpecSectionId == specId);
    }

    [Fact]
    public async Task SelectSpecSection_ArchivedSection_Throws()
    {
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        var specId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _specSections.Seed(new SpecSectionDetailsDto
        {
            SpecSectionId = specId,
            Status = SpecSectionStatus.Archived,
        });
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        var act = () => _service.SelectSpecSectionAsync(project.Id, specId);

        await act.Should().ThrowAsync<InvariantViolationException>()
            .WithMessage("*archived*");
    }

    [Fact]
    public async Task DeselectSpecSection_ReferencedBySubmittal_Throws()
    {
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        var specId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        project.SelectSpecSection(specId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _submittals.SeedReferencedSpecSection(project.Id, specId);
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        var act = () => _service.DeselectSpecSectionAsync(project.Id, specId);

        await act.Should().ThrowAsync<InvariantViolationException>();
    }
}