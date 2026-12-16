using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Tests.Domain.Fixtures;
using SubmittalTracker.Tests.Infrastructure.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Infrastructure.Persistence.Integration;

/// <summary>
/// The Data Model explicitly has no soft-delete columns. Records are removed
/// physically when removal is legitimate, and "logical deletion" is expressed
/// through terminal statuses. If a future change introduces a soft-delete
/// column, this test fails — surfacing the architectural drift.
/// </summary>
public sealed class SoftDeleteAbsenceTests
{
    [Fact]
    public async Task NoEntityHasAnIsDeletedOrDeletedAtColumn()
    {
        await using var db = await TestDatabase.CreateAsync();

        var forbidden = new[] { "IsDeleted", "DeletedAt", "DeletedBy" };

        foreach (var entityType in db.Context.Model.GetEntityTypes())
        {
            var offending = entityType.GetProperties()
                .Where(p => forbidden.Contains(p.Name, StringComparer.OrdinalIgnoreCase))
                .Select(p => $"{entityType.ClrType.Name}.{p.Name}")
                .ToArray();

            offending.Should().BeEmpty(
                "soft-delete columns are not part of the Data Model — terminal statuses handle logical deletion");
        }
    }

    [Fact]
    public async Task ArchivingACompany_DoesNotRemoveTheRow()
    {
        await using var db = await TestDatabase.CreateAsync();

        var company = TestData.NewCompany();
        db.Context.ResponsibleCompanies.Add(company);
        await db.Context.SaveChangesAsync();

        company.Archive();
        await db.Context.SaveChangesAsync();

        db.Context.Entry(company).State.Should().Be(EntityState.Unchanged);
        var reloaded = await db.Context.ResponsibleCompanies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == company.Id);

        reloaded.Should().NotBeNull("archiving changes Status, not row existence");
    }
}