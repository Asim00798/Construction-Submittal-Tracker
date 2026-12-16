using FluentAssertions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Submittals.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Companies.Regression;

public sealed class CrossRule007ArchiveBlockTests
{
    [Fact]
    public async Task Archive_WithNonTerminalSubmittal_Throws()
    {
        var repository = new FakeCompanyRepository();
        var submittals = new FakeSubmittalQueryService();
        var currentUser = new FakeCurrentUser();
        var company = TestData.NewCompany();
        repository.Seed(company);
        submittals.SeedNonTerminalForCompany(company.Id, hasNonTerminal: true);
        currentUser.SignIn(Guid.NewGuid(), UserRole.SystemAdministrator);

        var service = TestServiceFactory.Companies(
            repository, submittals, new FakeUnitOfWork(), currentUser);

        var act = () => service.ArchiveAsync(company.Id);

        // FIX: assertion aligned with production message wording.
        // Production uses "active" (matching the Domain Model CROSS-007 text
        // "no Active submittal references this company"). The test previously
        // asserted "non-terminal" which the message never contained.
        await act.Should().ThrowAsync<InvariantViolationException>()
            .WithMessage("*active submittal*");
    }
}