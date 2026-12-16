using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Infrastructure.Persistence.Transaction;
using SubmittalTracker.Tests.Domain.Fixtures;
using SubmittalTracker.Tests.Infrastructure.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Infrastructure.Persistence.Integration;

/// <summary>
/// Verifies optimistic concurrency. Two contexts load the same row; one saves
/// first; the second save must fail with the translated ConcurrencyConflictException
/// so the Application layer can surface "reload and retry" to the user.
/// </summary>
public sealed class ConcurrencyTokenTests
{
    [Fact]
    public async Task ConcurrentUpdate_OnSameRow_ThrowsConcurrencyConflictException()
    {
        await using var db = await TestDatabase.CreateAsync();

        var project = TestData.NewProject();
        db.Context.Projects.Add(project);
        await db.Context.SaveChangesAsync();

        // Two independent contexts, both load the same row.
        await using var contextA = db.NewContext();
        await using var contextB = db.NewContext();

        var projectA = await contextA.Projects.FirstAsync(p => p.Id == project.Id);
        var projectB = await contextB.Projects.FirstAsync(p => p.Id == project.Id);

        projectA.ChangeDefaultReviewPeriod(21);
        await new UnitOfWork(contextA).SaveChangesAsync();

        projectB.ChangeDefaultReviewPeriod(28);

        var act = () => new UnitOfWork(contextB).SaveChangesAsync();

        await act.Should().ThrowAsync<ConcurrencyConflictException>(
            "a rowversion mismatch must be translated to ConcurrencyConflictException, not DbUpdateConcurrencyException");
    }
}