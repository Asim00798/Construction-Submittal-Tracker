using SubmittalTracker.Domain.Submittals.Enums;

namespace SubmittalTracker.Application.Submittals.Dtos;

public sealed record SubmittalListFilter
{
    public Guid? ProjectId { get; init; }
    public Guid? SpecSectionId { get; init; }
    public SubmittalStatus? Status { get; init; }
    public Guid? ResponsibleCompanyId { get; init; }
    public string? SearchTerm { get; init; }

    /// <summary>Scope to submittals whose project the given user is a member of.</summary>
    public Guid? MemberUserId { get; init; }

    /// <summary>Scope to submittals whose current revision is assigned to the given reviewer.</summary>
    public Guid? ReviewerUserId { get; init; }

    /// <summary>Only submittals whose current review cycle is overdue (ReturnByDate &lt; today, no decision).</summary>
    public bool? Overdue { get; init; }

    /// <summary>Only non-terminal submittals (Draft / Submitted / UnderReview / AwaitingAck / RevisionRequired).</summary>
    public bool? NonTerminalOnly { get; init; }

    /// <summary>Reference date for overdue comparison. Defaults to UTC today when null.</summary>
    public DateOnly? Today { get; init; }
}