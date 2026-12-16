using FluentAssertions;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Infrastructure.Persistence.Transaction;
using SubmittalTracker.Tests.Infrastructure.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Infrastructure.Persistence.Integration;

public sealed class ConstraintTranslationTests
{
    [Fact]
    public async Task UniqueConstraintViolation_ThrowsConflictException()
    {
        await using var db = await TestDatabase.CreateAsync();

        // Seed one SpecSection with code "03 30 00".
        var first = SpecSection.Create(SpecSectionCode.Create("03 30 00"), "First");
        db.Context.SpecSections.Add(first);
        await db.Context.SaveChangesAsync();

        // FIX: the previous test added a duplicate ResponsibleCompany with
        // the same *Id* — EF Core rejects that client-side before SQL runs
        // (InvalidOperationException from tracking, not DbUpdateException from
        // the DB), so the translation path was never exercised.
        //
        // Use a distinct Id but the same Code. IX_SpecSections_Code is a
        // unique index — the second insert reaches SQL and produces a
        // SqlException 2601, which UnitOfWork translates to ConflictException.
        var second = SpecSection.Create(SpecSectionCode.Create("03 30 00"), "Second");
        db.Context.SpecSections.Add(second);

        var uow = new UnitOfWork(db.Context);
        var act = () => uow.SaveChangesAsync();

        await act.Should().ThrowAsync<ConflictException>(
            "unique-constraint violations must be translated to a domain-meaningful exception");
    }
}