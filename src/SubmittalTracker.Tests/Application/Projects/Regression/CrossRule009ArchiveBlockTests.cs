using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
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

namespace SubmittalTracker.Tests.Application.Projects.Regression;

/// <summary>
/// CROSS-009 — a project cannot be archived while it has non-terminal
/// submittals. This rule must be enforced by the Application layer before
/// the domain Archive() call — the domain has no visibility into other
/// aggregates.
/// </summary>
public sealed class CrossRule009ArchiveBlockTests
{
    [Fact]
    public async Task Archive_WithDraftSubmittal_Throws()
    {
        var repository = new FakeProjectRepository();
        var query = new FakeProjectQueryService();
        var submittals = new FakeSubmittalQueryService();
        var currentUser = new FakeCurrentUser();
        var project = TestData.NewProject();
        var pmId = Guid.NewGuid();
        project.AddMember(pmId, pmId, TestData.Now);
        repository.Seed(project);
        query.SeedMembership(project.Id, pmId);
        submittals.SeedNonTerminalForProject(project.Id, hasNonTerminal: true);
        currentUser.SignIn(pmId, UserRole.ProjectManager);

        var service = TestServiceFactory.Projects(
            repository, query, new FakeSpecSectionQueryService(), submittals,
            new FakeUserQueryService(), new FakeUnitOfWork(), new FakeClock(), currentUser);

        var act = () => service.ArchiveAsync(project.Id);

        await act.Should().ThrowAsync<InvariantViolationException>();
    }
}