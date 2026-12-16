using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.SpecSections.Enums;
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
using Xunit;

namespace SubmittalTracker.Tests.Application.Submittals.Unit;

public sealed class CreateSubmittalTests
{
    private readonly FakeSubmittalRepository _repository = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeSpecSectionQueryService _specSections = new();
    private readonly FakeCompanyQueryService _companies = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Submittals.Services.SubmittalsService _service;

    public CreateSubmittalTests()
    {
        _service = TestServiceFactory.Submittals(
            _repository,
            TestServiceFactory.NumberGenerator(_repository),
            _projects, _specSections, _companies,
            new FakeUserQueryService(),
            new FakeFileStorage(), new FakeFileUploadValidator(),
            new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task CreateSubmittal_WithValidContext_Succeeds()
    {
        var projectId = Guid.NewGuid();
        var specSectionId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var submitterId = Guid.NewGuid();

        _projects.Seed(new ProjectDetailsDto
        {
            ProjectId = projectId,
            Status = ProjectStatus.Active,
            SpecSectionIds = new List<Guid> { specSectionId },
        });
        _projects.SeedMembership(projectId, submitterId);
        _specSections.Seed(new SubmittalTracker.Application.SpecSections.Dtos.SpecSectionDetailsDto
        {
            SpecSectionId = specSectionId,
            Code = "03 30 00",
            Status = SpecSectionStatus.Active,
        });
        _companies.Seed(new SubmittalTracker.Application.Companies.Dtos.CompanyDetailsDto
        {
            CompanyId = companyId,
            Status = CompanyStatus.Active,
        });
        _currentUser.SignIn(submitterId, UserRole.Submitter);

        var result = await _service.CreateSubmittalAsync(new CreateSubmittalRequest
        {
            ProjectId = projectId,
            SpecSectionId = specSectionId,
            ResponsibleCompanyId = companyId,
            Type = SubmittalType.ShopDrawing,
            Title = "Test submittal",
        });

        result.SubmittalId.Should().NotBeEmpty();
        result.Number.Should().Be("03 30 00-001");
    }

    [Fact]
    public async Task CreateSubmittal_NonMember_Throws()
    {
        var projectId = Guid.NewGuid();
        var submitterId = Guid.NewGuid();
        _projects.Seed(new ProjectDetailsDto
        {
            ProjectId = projectId,
            Status = ProjectStatus.Active,
            SpecSectionIds = new List<Guid>(),
        });
        _currentUser.SignIn(submitterId, UserRole.Submitter);

        var act = () => _service.CreateSubmittalAsync(new CreateSubmittalRequest
        {
            ProjectId = projectId,
            SpecSectionId = Guid.NewGuid(),
            ResponsibleCompanyId = Guid.NewGuid(),
            Type = SubmittalType.ShopDrawing,
            Title = "Test",
        });

        await act.Should().ThrowAsync<AuthorizationException>();
    }

    [Fact]
    public async Task CreateSubmittal_ArchivedProject_Throws()
    {
        var projectId = Guid.NewGuid();
        var submitterId = Guid.NewGuid();
        _projects.Seed(new ProjectDetailsDto
        {
            ProjectId = projectId,
            Status = ProjectStatus.Archived,
        });
        _projects.SeedMembership(projectId, submitterId);
        _currentUser.SignIn(submitterId, UserRole.Submitter);

        var act = () => _service.CreateSubmittalAsync(new CreateSubmittalRequest
        {
            ProjectId = projectId,
            SpecSectionId = Guid.NewGuid(),
            ResponsibleCompanyId = Guid.NewGuid(),
            Type = SubmittalType.ShopDrawing,
            Title = "Test",
        });

        await act.Should().ThrowAsync<SubmittalTracker.Domain.Shared.Exceptions.InvariantViolationException>();
    }
}