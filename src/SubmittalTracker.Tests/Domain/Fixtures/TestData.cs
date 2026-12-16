using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Projects.Entities;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.SpecSections.Entities;
using SubmittalTracker.Domain.SpecSections.ValueObjects;
using SubmittalTracker.Domain.Submittals.Entities;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Submittals.ValueObjects;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Tests.Domain.Fixtures;

/// <summary>
/// Canonical domain entity factories. Basic factories build entities from
/// scratch; stateful factories drive the submittal state machine so tests
/// can start from any lifecycle point without duplicating transitions.
/// </summary>
public static class TestData
{
    // ── Fixed values ────────────────────────────────────────────────
    //
    // Every stateful factory uses these fixed timestamps — tests that
    // depend on a specific "now" reference them by name rather than
    // re-creating DateTimeOffset.UtcNow, which keeps test dates
    // deterministic across runs.

    public static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);
    public const string DefaultSpecCode = "03 30 00";

    // ── Basic entity factories ──────────────────────────────────────

    public static User NewSubmitter() =>
        User.Create("submitter@test.local", "Submitter Test", UserRole.Submitter);

    public static User NewPm() =>
        User.Create("pm@test.local", "PM Test", UserRole.ProjectManager);

    public static User NewReviewer() =>
        User.Create("reviewer@test.local", "Reviewer Test", UserRole.TechnicalReviewer);

    public static User NewAdmin() =>
        User.Create("admin@test.local", "Admin Test", UserRole.SystemAdministrator);

    public static Project NewProject(
        string number = "P-001",
        string name = "Test Project",
        int reviewPeriodDays = 14) =>
        Project.Create(number, name, reviewPeriodDays);

    public static SpecSection NewSpecSection(
        string code = DefaultSpecCode,
        string title = "Cast-in-Place Concrete") =>
        SpecSection.Create(SpecSectionCode.Create(code), title);

    public static ResponsibleCompany NewCompany(string name = "Test Company") =>
        ResponsibleCompany.Create(name, CompanyType.Subcontractor);

    public static SubmittalNumber NextNumber(int sequence = 1) =>
        SubmittalNumber.Create(SpecSectionCode.Create(DefaultSpecCode), sequence);

    // ── Stateful submittal factories ────────────────────────────────
    //
    // Each factory drives the state machine from Draft to the named
    // status. Actor IDs are attached to the TestSubmittal as the state
    // machine progresses — see the TestSubmittal docstring for the
    // actor lifecycle.

    /// <summary>
    /// Creates a fresh submittal in Draft. This is the base of every
    /// stateful factory — each subsequent one derives from Draft via
    /// one or more transitions.
    /// </summary>
    public static TestSubmittal Draft()
    {
        // The three placeholder parent IDs satisfy the FK on Submittal but
        // are not referenced by anything in this test — callers who need a
        // real parent should seed one and pass its ID. Named arguments
        // make the placeholder intent obvious.
        var submittal = Submittal.Create(
            projectId: Guid.NewGuid(),
            specSectionId: Guid.NewGuid(),
            responsibleCompanyId: Guid.NewGuid(),
            type: SubmittalType.ShopDrawing,
            number: NextNumber(),
            title: "Test submittal");

        // Draft has only the submitter — PmId and ReviewerId stay empty
        // until later transitions populate them (see the with-expressions
        // in Submitted/UnderReview below).
        return new TestSubmittal(
            Submittal: submittal,
            SubmitterId: Guid.NewGuid(),
            ReviewerId: Guid.Empty,
            PmId: Guid.Empty);
    }

    public static TestSubmittal Submitted()
    {
        // Step 1 — Start from Draft.
        var draft = Draft();

        // Step 2 — Attach a document (INV-S-001 requires ≥ 1 before
        //          submission) and submit the initial revision.
        draft.Submittal.AddDocument(FileReference.Create(Guid.NewGuid()));
        draft.Submittal.SubmitRevision(draft.SubmitterId, Now, 14);

        // Step 3 — Attach the PM actor ID — the PM performs the next
        //          transition (AssignReviewer).
        return draft with { PmId = Guid.NewGuid() };
    }

    public static TestSubmittal UnderReview()
    {
        // Step 1 — Start from Submitted.
        var submitted = Submitted();

        // Step 2 — Assign a reviewer (the Submitted → UnderReview
        //          transition, performed by the PM).
        var reviewerId = Guid.NewGuid();
        submitted.Submittal.AssignReviewer(reviewerId, submitted.PmId, Now);

        // Step 3 — Attach the reviewer actor ID — the reviewer performs
        //          the next transition (RecordDecision).
        return submitted with { ReviewerId = reviewerId };
    }

    // ── Decided states (UnderReview + one decision) ─────────────────
    //
    // Each of these is a one-line call to WithDecision — the factory name
    // expresses the transition result, the arguments express the decision.
    // Invariant INV-RV-002 (comments required for R&R and Rejected;
    // optional otherwise) is exercised by the argument values below.

    public static TestSubmittal Approved() =>
        WithDecision(UnderReview(), ReviewDecision.Approved, comments: null);

    public static TestSubmittal ApprovedAsNoted() =>
        WithDecision(UnderReview(), ReviewDecision.ApprovedAsNoted, "notes");

    public static TestSubmittal RevisionRequired() =>
        WithDecision(UnderReview(), ReviewDecision.ReviseAndResubmit, "fix it");

    public static TestSubmittal Rejected() =>
        WithDecision(UnderReview(), ReviewDecision.Rejected, "wrong product");

    // ── Terminal states ─────────────────────────────────────────────

    public static TestSubmittal Closed()
    {
        // Step 1 — Start from ApprovedAsNoted — the only status from
        //          which Acknowledge is a legal transition (STATE-010).
        var ack = ApprovedAsNoted();

        // Step 2 — Acknowledge the reviewer's notes (the AwaitingAck →
        //          Closed transition).
        ack.Submittal.Acknowledge(ack.SubmitterId, "noted", Now);

        return ack;
    }

    public static TestSubmittal Withdrawn()
    {
        // Step 1 — Start from Draft — the only status from which Withdraw
        //          is legal.
        var draft = Draft();

        // Step 2 — Withdraw (the transition to the terminal Withdrawn
        //          status).
        draft.Submittal.Withdraw("no longer needed", draft.SubmitterId, Now);

        return draft;
    }

    public static TestSubmittal Abandoned()
    {
        // Step 1 — Start from RevisionRequired — the only status from
        //          which Abandon is legal.
        var rnr = RevisionRequired();

        // Step 2 — Abandon (the transition to the terminal Abandoned
        //          status).
        rnr.Submittal.Abandon("not pursuing", rnr.SubmitterId, Now);

        return rnr;
    }

    // ── Shared transition helper ────────────────────────────────────

    /// <summary>
    /// Drives the submittal through the UnderReview → decided transition
    /// with the given decision and comments. Used by the four
    /// decided-state factories; the source must be in UnderReview
    /// (guaranteed by the caller — this is private).
    /// </summary>
    private static TestSubmittal WithDecision(
        TestSubmittal source, ReviewDecision decision, string? comments)
    {
        source.Submittal.RecordDecision(source.ReviewerId, decision, comments, Now);
        return source;
    }
}

/// <summary>
/// Wraps a <see cref="Submittal"/> with the actor IDs used to drive it into
/// its current state, so tests can invoke subsequent transitions with
/// correct actors.
/// <para>
/// Actor IDs are populated as the state machine progresses:
/// <list type="bullet">
///   <item><b>SubmitterId</b> — always set (available from Draft onward).
///   Used for <c>SubmitRevision</c>, <c>Acknowledge</c>, <c>Withdraw</c>,
///   and <c>Abandon</c>.</item>
///   <item><b>PmId</b> — set from Submitted onward (after the initial
///   submission). Used for <c>AssignReviewer</c>,
///   <c>ReassignReviewer</c>, and Return-By operations.</item>
///   <item><b>ReviewerId</b> — set from UnderReview onward (after reviewer
///   assignment). Used for <c>RecordDecision</c>.</item>
/// </list>
/// An actor ID that is <see cref="Guid.Empty"/> means the submittal has not
/// yet reached the state where that actor participates.
/// </para>
/// </summary>
public sealed record TestSubmittal(
    Submittal Submittal,
    Guid SubmitterId,
    Guid ReviewerId,
    Guid PmId);