using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Submittals.ValueObjects;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Tests.Infrastructure.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Infrastructure.Persistence.Integration;

public sealed class CircularForeignKeyTests
{
    [Fact]
    public async Task CreateSubmittal_WithInitialRevision_PersistsAllRows()
    {
        // Step 1 — Seed FK-parent rows: Project, SpecSection, ResponsibleCompany,
        //          and the User who will be recorded as the document's uploader.
        await using var db = await TestDatabase.CreateAsync();
        var seed = await SeedParentRowsAsync(db.Context);

        // Step 2 — Build the Submittal aggregate with an initial revision and
        //          one attached document.
        var submittal = BuildSubmittalWithDocument(seed);

        // Step 3 — Stage the aggregate and pre-set the document's uploader
        //          (see StageDocumentUploader for why this is required).
        db.Context.Submittals.Add(submittal);
        StageDocumentUploader(db.Context, seed.Uploader.Id);

        // Step 4 — Persist.
        await db.Context.SaveChangesAsync();

        // Step 5 — Reload the graph and assert the persisted state.
        var reloaded = await ReloadWithRevisionsAsync(db.Context, submittal.Id);
        reloaded.Revisions.Should().HaveCount(1);
        reloaded.Status.Should().Be(SubmittalStatus.Draft);
    }

    // ── Helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Seeds the four FK-parent rows a <see cref="Submittal"/> requires.
    /// Must run before <see cref="BuildSubmittalWithDocument"/> — the
    /// aggregate references the parents by Id only, but the FKs are enforced
    /// at insert time. Returns the parents so the caller can pass their Ids
    /// to <c>Submittal.Create</c>.
    /// </summary>
    private static async Task<SeedEntities> SeedParentRowsAsync(SubmittalTrackerDbContext context)
    {
        var project = Project.Create("P-EX01", "FK Test", 14);
        var spec = SpecSection.Create(SpecSectionCode.Create("03 30 00"), "Concrete");
        var company = ResponsibleCompany.Create("Test Co", CompanyType.Subcontractor);
        var uploader = User.Create("uploader@test.local", "Uploader", UserRole.Submitter);

        context.Projects.Add(project);
        context.SpecSections.Add(spec);
        context.ResponsibleCompanies.Add(company);
        context.BusinessUsers.Add(uploader);
        await context.SaveChangesAsync();

        return new SeedEntities(project, spec, company, uploader);
    }

    private sealed record SeedEntities(
        Project Project,
        SpecSection SpecSection,
        ResponsibleCompany Company,
        User Uploader);

    /// <summary>
    /// Builds the <see cref="Submittal"/> aggregate with its initial revision
    /// (via <c>Submittal.Create</c> → <c>InitializeFirstRevision</c>) and one
    /// attached document. Not persisted — the caller adds it to the context.
    /// </summary>
    private static Submittal BuildSubmittalWithDocument(SeedEntities seed)
    {
        var submittal = Submittal.Create(
            seed.Project.Id,
            seed.SpecSection.Id,
            seed.Company.Id,
            SubmittalType.ShopDrawing,
            SubmittalNumber.Create(SpecSectionCode.Create("03 30 00"), 1),
            "Test submittal");
        submittal.AddDocument(FileReference.Create(Guid.NewGuid()));
        return submittal;
    }

    /// <summary>
    /// Pre-sets <c>CreatedByUserId</c> on the added <see cref="SubmittalDocument"/>
    /// entries.
    /// <para>
    /// <b>Why this is needed:</b> <c>SubmittalDocument.CreatedByUserId</c> maps
    /// to <c>UploadedByUserId</c>, which is NOT NULL with an FK to
    /// <c>Users.UserId</c>. The <c>BaseEntityAuditInterceptor</c> only sets
    /// <c>CreatedByUserId</c> when there is an <c>HttpContext</c> with an
    /// authenticated principal — this integration test has no HttpContext, so
    /// the interceptor skips the field. Without a pre-set, the insert fails on
    /// NOT NULL; without a real user Id, the insert fails on FK.
    /// </para>
    /// <para>
    /// Uses EF's <c>Property</c> API to bypass <c>BaseEntity.CreatedByUserId</c>'s
    /// internal setter (no reflection needed).
    /// </para>
    /// </summary>
    private static void StageDocumentUploader(SubmittalTrackerDbContext context, Guid uploaderId)
    {
        foreach (var entry in context.ChangeTracker.Entries<SubmittalDocument>())
        {
            entry.Property(nameof(BaseEntity.CreatedByUserId)).CurrentValue = uploaderId;
        }
    }

    /// <summary>
    /// Reloads the submittal with its revisions — <c>AsNoTracking</c> so the
    /// assertion sees the persisted state, not the tracked instance that was
    /// just saved.
    /// </summary>
    private static Task<Submittal> ReloadWithRevisionsAsync(
        SubmittalTrackerDbContext context, Guid submittalId) =>
        context.Submittals
            .Include(s => s.Revisions)
            .AsNoTracking()
            .FirstAsync(s => s.Id == submittalId);
}