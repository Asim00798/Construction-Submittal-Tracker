using FluentAssertions;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Submittals.Services;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Tests.Application.Companies.Doubles;
using SubmittalTracker.Tests.Application.Projects.Doubles;
using SubmittalTracker.Tests.Application.Shared.Doubles;
using SubmittalTracker.Tests.Application.Shared.Factories;
using SubmittalTracker.Tests.Application.Shared.Files.Doubles;
using SubmittalTracker.Tests.Application.SpecSections.Doubles;
using SubmittalTracker.Tests.Application.Users.Doubles;
using SubmittalTracker.Tests.Domain.Fixtures;
using Xunit;

namespace SubmittalTracker.Tests.Application.Submittals.Unit;

/// <summary>
/// Verifies the <see cref="CancellationToken"/> is honored end-to-end through
/// the Application layer. The recording fakes live in
/// <c>CancellationTokenPropagationTests.Fakes.cs</c> — split by partial class
/// per ADR-0017's "large class" pattern, so this file keeps the tests readable
/// while the fakes stay local to the class (not promoted to a shared Doubles/
/// folder, because they have exactly one consumer).
/// </summary>
public sealed partial class CancellationTokenPropagationTests
{
    // ── Fixture ─────────────────────────────────────────────────────

    private readonly RecordingSubmittalRepository _repository = new();
    private readonly RecordingUnitOfWork _uow = new();
    private readonly FakeProjectQueryService _projects = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly SubmittalsService _service;

    public CancellationTokenPropagationTests()
    {
        _service = TestServiceFactory.Submittals(
            repository: _repository,
            numberGenerator: TestServiceFactory.NumberGenerator(_repository),
            projects: _projects,
            specSections: new FakeSpecSectionQueryService(),
            companies: new FakeCompanyQueryService(),
            users: new FakeUserQueryService(),
            fileStorage: new FakeFileStorage(),
            fileUploadValidator: new FakeFileUploadValidator(),
            uow: _uow,
            clock: new FakeClock(),
            currentUser: _currentUser);
    }

    // ── Propagation ─────────────────────────────────────────────────

    [Fact]
    public async Task RecordDecision_PropagatesTokenToTransactionWrapper()
    {
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        var submittal = SeedUnderReviewSubmittalForReviewer();

        await _service.RecordDecisionAsync(submittal.Id, ReviewDecision.Approved, comments: null, token);

        _uow.LastExecuteToken.Should().Be(token,
            "the transaction wrapper is the boundary the token must cross first — if it is " +
            "dropped here, no downstream call can honor a client's cancel");
    }

    [Fact]
    public async Task RecordDecision_PropagatesTokenToRepositoryCalls()
    {
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        var submittal = SeedUnderReviewSubmittalForReviewer();

        await _service.RecordDecisionAsync(submittal.Id, ReviewDecision.Approved, comments: null, token);

        _repository.LastGetByIdToken.Should().Be(token,
            "the repository must receive the same token the transaction wrapper received — " +
            "a refactor that constructs a linked token without the original would break " +
            "cancellation propagation silently");
    }

    // ── Short-circuit ───────────────────────────────────────────────

    [Fact]
    public async Task RecordDecision_PreCancelledToken_ThrowsOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var submittal = SeedUnderReviewSubmittalForReviewer();

        var act = () => _service.RecordDecisionAsync(
            submittal.Id, ReviewDecision.Approved, comments: null, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>(
            "the token is already cancelled when the operation starts; the first token-aware " +
            "call must abort — the operation must not attempt partial work");
    }

    [Fact]
    public async Task RecordDecision_PreCancelledToken_DoesNotInvokeSaveChanges()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var submittal = SeedUnderReviewSubmittalForReviewer();

        var act = () => _service.RecordDecisionAsync(
            submittal.Id, ReviewDecision.Approved, comments: null, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();

        _uow.SaveChangesCallCount.Should().Be(0,
            "a cancelled request must never reach SaveChanges — reaching it would persist " +
            "state on a request the client has already abandoned");
    }

    // ── Fixture helper ──────────────────────────────────────────────

    /// <summary>
    /// Seeds a submittal in UnderReview state with the current user signed in
    /// as the assigned reviewer, and the reviewer is a project member.
    /// </summary>
    private Submittal SeedUnderReviewSubmittalForReviewer()
    {
        var test = TestData.UnderReview();
        _repository.Seed(test.Submittal);

        _projects.Seed(new ProjectDetailsDto
        {
            ProjectId = test.Submittal.ProjectId,
            Status = ProjectStatus.Active,
        });
        _projects.SeedMembership(test.Submittal.ProjectId, test.ReviewerId);

        _currentUser.SignIn(test.ReviewerId, UserRole.TechnicalReviewer);

        return test.Submittal;
    }
}