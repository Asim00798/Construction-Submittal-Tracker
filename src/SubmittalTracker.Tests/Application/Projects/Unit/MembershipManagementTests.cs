using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Users.Dtos;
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

public sealed class MembershipManagementTests
{
    private readonly FakeProjectRepository _repository = new();
    private readonly FakeProjectQueryService _query = new();
    private readonly FakeUserQueryService _users = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalTracker.Application.Projects.Services.ProjectsService _service;

    public MembershipManagementTests()
    {
        _service = TestServiceFactory.Projects(
            _repository, _query, new FakeSpecSectionQueryService(), new FakeSubmittalQueryService(),
            _users, new FakeUnitOfWork(), new FakeClock(), _currentUser);
    }

    [Fact]
    public async Task AddMember_ActiveUser_Succeeds()
    {
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        var newUserId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _users.Seed(new UserDetailsDto { UserId = newUserId, Status = UserStatus.Active });
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        await _service.AddMemberAsync(project.Id, newUserId);

        project.Memberships.Should().Contain(m => m.UserId == newUserId);
    }

    [Fact]
    public async Task AddMember_DeactivatedUser_Throws()
    {
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        var deactivatedId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        _repository.Seed(project);
        _query.SeedMembership(project.Id, pmId);
        _users.Seed(new UserDetailsDto { UserId = deactivatedId, Status = UserStatus.Deactivated });
        _currentUser.SignIn(pmId, UserRole.ProjectManager);

        var act = () => _service.AddMemberAsync(project.Id, deactivatedId);

        await act.Should().ThrowAsync<InvariantViolationException>()
            .WithMessage("*deactivated*");
    }
}