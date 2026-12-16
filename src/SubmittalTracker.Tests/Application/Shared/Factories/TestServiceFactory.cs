using Microsoft.Extensions.Logging.Abstractions;
using SubmittalTracker.Application.Companies.Contracts;
using SubmittalTracker.Application.Companies.Services;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Services;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.SpecSections.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Internal;
using SubmittalTracker.Application.Submittals.Services;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Application.Users.Services;

namespace SubmittalTracker.Tests.Application.Shared.Factories;

/// <summary>
/// Builder helpers for Application services. Every dependency is optional
/// and defaults to a real fake — tests override only what they need. This
/// keeps each test's intent visible by removing constructor noise.
/// </summary>
public static class TestServiceFactory
{
    public static SubmittalsService Submittals(
        ISubmittalRepository repository,
        SubmittalNumberGenerator numberGenerator,
        IProjectQueryService projects,
        ISpecSectionQueryService specSections,
        ICompanyQueryService companies,
        IUserQueryService users,
        IFileStorageService fileStorage,
        IFileUploadValidator fileUploadValidator,
        IUnitOfWork uow,
        IClock clock,
        ICurrentUserService currentUser)
        => new(repository, numberGenerator, projects, specSections, companies, users,
               fileStorage, fileUploadValidator, uow, clock, currentUser,
               NullLogger<SubmittalsService>.Instance);

    public static SubmittalNumberGenerator NumberGenerator(ISubmittalRepository repository)
        => new(repository);

    public static ProjectsService Projects(
        IProjectRepository repository,
        IProjectQueryService query,
        ISpecSectionQueryService specSections,
        ISubmittalQueryService submittals,
        IUserQueryService users,
        IUnitOfWork uow,
        IClock clock,
        ICurrentUserService currentUser)
        => new(repository, query, specSections, submittals, users, uow, clock, currentUser,
               NullLogger<ProjectsService>.Instance);

    public static CompaniesService Companies(
        ICompanyRepository repository,
        ISubmittalQueryService submittals,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
        => new(repository, submittals, uow, currentUser,
               NullLogger<CompaniesService>.Instance);

    public static UsersService Users(
        IUserRepository repository,
        IUserQueryService query,
        IUserProvisioningService provisioning,
        ISubmittalQueryService submittals,
        IUnitOfWork uow,
        IClock clock,
        ICurrentUserService currentUser,
        IUserSessionManager sessions)
        => new(repository, query, provisioning, submittals, uow, clock, currentUser, sessions,
               NullLogger<UsersService>.Instance);
}