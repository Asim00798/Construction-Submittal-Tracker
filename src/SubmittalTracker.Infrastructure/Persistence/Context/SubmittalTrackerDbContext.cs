using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.FileStorage.Entities;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Context;

/// <summary>
/// Central DbContext. Extends IdentityDbContext so AspNetUsers/AspNetRoles etc. are created
/// automatically. Domain entities are configured via IEntityTypeConfiguration discovery.
/// </summary>
public sealed class SubmittalTrackerDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public SubmittalTrackerDbContext(DbContextOptions<SubmittalTrackerDbContext> options)
        : base(options) { }

    /// <summary>
    /// Defines DbSets for aggregate roots only. Child entities are accessed
    /// through their parent aggregate's navigation properties and configured
    /// using IEntityTypeConfiguration implementations discovered by
    /// ApplyConfigurationsFromAssembly in OnModelCreating.
    ///
    /// Aggregate roots and their DbSet properties:
    /// - Project: Projects
    /// - SpecSection: SpecSections
    /// - ResponsibleCompany: ResponsibleCompanies
    /// - User: BusinessUsers
    /// - Submittal: Submittals
    ///
    /// Child entities and their access paths:
    /// - ProjectSpecSection: Project.SpecSections
    /// - ProjectMembership: Project.Memberships
    /// - Revision: Submittal.Revisions
    /// - SubmittalDocument: Revision.Documents
    /// - Review: Revision.Review
    /// - Acknowledgement: Revision.Acknowledgement
    /// - ReturnByOverride: Revision.ReturnByOverrides (internal)
    /// - StatusTransition: Submittal.StatusTransitions (internal)
    /// - ReviewReassignment: Review.Reassignments (internal)
    ///
    /// Child entities do not require dedicated DbSet properties. EF Core discovers
    /// them through aggregate navigation properties or explicit model registration.
    /// Their configurations are applied through ApplyConfigurationsFromAssembly,
    /// and they are included automatically in migrations as part of the EF Core model.
    /// 
    /// Association entities (ProjectSpecSection and ProjectMembership) can be
    /// accessed directly through _context.Set&lt;T&gt;() in query services
    /// requiring direct access. They do not have dedicated DbSet properties
    /// because they are not aggregate roots.
    /// </summary>

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<SpecSection> SpecSections => Set<SpecSection>();
    public DbSet<ResponsibleCompany> ResponsibleCompanies => Set<ResponsibleCompany>();
    public DbSet<Submittal> Submittals => Set<Submittal>();

    // File storage
    public DbSet<StoredFile> Files => Set<StoredFile>();

    /// <summary>
    /// Represents domain business users. Named "BusinessUsers" rather than
    /// "Users" to avoid hiding IdentityDbContext's inherited
    /// DbSet&lt;ApplicationUser&gt; Users property.
    ///
    /// The inherited Users property represents Identity's principal set
    /// (AspNetUsers). Hiding it with a different type (DbSet&lt;User&gt;)
    /// causes EF Core's model builder to encounter conflicting "Users"
    /// registrations and fail with "cannot convert User to ApplicationUser".
    ///
    /// ApplicationUser and User are linked by their shared Guid Id,
    /// maintained by UserProvisioningService. No EF relationship or
    /// foreign key is configured between them.
    ///
    /// See ADR-0001 (framework-free Domain) and Security Design §4.4.
    /// </summary>
    public DbSet<User> BusinessUsers => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // CRITICAL: base configures Identity tables (AspNetUsers, AspNetRoles, etc.)
        base.OnModelCreating(modelBuilder);

        /// <summary>
        /// Discovers and applies all IEntityTypeConfiguration implementations
        /// in the Infrastructure assembly (15 configurations across 6 modules).
        ///
        /// Modules:
        /// - Companies: ResponsibleCompanyConfiguration
        /// - Projects: ProjectConfiguration, ProjectSpecSectionConfiguration,
        ///   ProjectMembershipConfiguration
        /// - SpecSections: SpecSectionConfiguration
        /// - Submittals: SubmittalConfiguration, RevisionConfiguration,
        ///   SubmittalDocumentConfiguration, ReviewConfiguration,
        ///   AcknowledgementConfiguration, ReturnByOverrideConfiguration,
        ///   StatusTransitionConfiguration, ReviewReassignmentConfiguration
        /// - Users: UserConfiguration
        ///
        /// Internal audit types (StatusTransition, ReturnByOverride, and
        /// ReviewReassignment) require either explicit-interface implementation
        /// or public accessibility. Using an internal type as a parameter of a
        /// public Configure method triggers CS0051, which is an accessibility
        /// issue separate from InternalsVisibleTo.
        /// </summary>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SubmittalTrackerDbContext).Assembly);
    }
}