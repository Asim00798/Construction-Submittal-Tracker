using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Submittals.Entities.Audit;
using SubmittalTracker.Domain.Submittals.Entities.Revisions;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Submittals.ValueObjects;

namespace SubmittalTracker.Domain.Submittals.Entities;

/// <summary>
/// Represents an aggregate root for a submittal life cycle.
/// Owns revisions, reviews, acknowledgements, and status transition audit records.
/// </summary>
/// <remarks>
/// This is the primary declaration of the partial class. The remaining members
/// are declared across <c>Submittal.Submission.cs</c>, <c>Submittal.Review.cs</c>,
/// <c>Submittal.ReturnBy.cs</c>, <c>Submittal.Termination.cs</c>, and
/// <c>Submittal.StateMachine.cs</c>, <c>Submittal.Revision.cs</c> The split is organizational only — the compiled
/// type is a single class.
/// </remarks>
public sealed partial class Submittal : BaseEntity
{
    private readonly List<Revision> _revisions = new();
    private readonly List<StatusTransition> _statusTransitions = new();

    public Guid SubmittalId => Id;
    public Guid ProjectId { get; private set; }
    public Guid SpecSectionId { get; private set; }
    public Guid ResponsibleCompanyId { get; private set; }
    public SubmittalType Type { get; private set; }
    public SubmittalNumber Number { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public SubmittalStatus Status { get; private set; }
    public Guid? CurrentRevisionId { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    public IReadOnlyCollection<Revision> Revisions => _revisions;

    internal IReadOnlyCollection<StatusTransition> StatusTransitions => _statusTransitions;

    private Submittal()
    {
    }

    private Submittal(
        Guid projectId,
        Guid specSectionId,
        Guid responsibleCompanyId,
        SubmittalType type,
        SubmittalNumber number,
        string title) : base()
    {
        ProjectId = projectId;
        SpecSectionId = specSectionId;
        ResponsibleCompanyId = responsibleCompanyId;
        Type = type;
        Number = number;
        Title = title;
        Status = SubmittalStatus.Draft;

        InitializeFirstRevision();
    }

    // ── Factory Methods ─────────────────────────────────────────────

    public static Submittal Create(
        Guid projectId,
        Guid specSectionId,
        Guid responsibleCompanyId,
        SubmittalType type,
        SubmittalNumber number,
        string title)
    {
        Guard.NotEmpty(projectId, "Project id");
        Guard.NotEmpty(specSectionId, "Spec section id");
        Guard.NotEmpty(responsibleCompanyId, "Responsible company id");
        Guard.EnumDefined(type, "submittal type");
        Guard.NotNull(number, "Submittal number");
        Guard.NotNullOrWhiteSpace(title, 200, "Submittal title");

        return new Submittal(
            projectId,
            specSectionId,
            responsibleCompanyId,
            type,
            number,
            title.Trim());
    }

}