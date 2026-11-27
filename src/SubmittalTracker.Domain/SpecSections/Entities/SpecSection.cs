using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.SpecSections.Enums;
using SubmittalTracker.Domain.SpecSections.ValueObjects;

namespace SubmittalTracker.Domain.SpecSections.Entities;

/// <summary>
/// A CSI specification catalog entry (e.g. "03 30 00 Cast-in-Place Concrete").
/// Tenant-wide reference data; projects select a subset via <c>ProjectSpecSection</c>.
/// </summary>
public sealed class SpecSection : BaseEntity
{
    public SpecSectionCode Code { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public SpecSectionStatus Status { get; private set; }

    private SpecSection()
    {}

    private SpecSection(SpecSectionCode code, string title) : base()
    {
        Code = code;
        Title = title;
        Status = SpecSectionStatus.Active;
    }

    public static SpecSection Create(SpecSectionCode code, string title)
    {
        Guard.NotNull(code, "Spec section code");
        Guard.NotNullOrWhiteSpace(title, 200, "Spec section title");

        return new SpecSection(code, title.Trim());
    }

    public void Rename(string newTitle)
    {
        EnsureActive();
        Guard.NotNullOrWhiteSpace(newTitle, 200, "Spec section title");

        Title = newTitle.Trim();
    }

    public void Archive()
    {
        EnsureNotAlreadyArchived();
        Status = SpecSectionStatus.Archived;
    }

    public void Reactivate()
    {
        EnsureNotAlreadyActive();
        Status = SpecSectionStatus.Active;
    }

    // ── Guards ──────────────────────────────────────────────────────

    /// <summary>
    /// Archived spec sections are read-only — all data mutations must reactivate first.
    /// </summary>
    private void EnsureActive()
    {
        if (Status != SpecSectionStatus.Active)
            throw new InvalidStateTransitionException(
                "Cannot modify an archived spec section. Reactivate it first.");
    }

    private void EnsureNotAlreadyArchived()
    {
        if (Status == SpecSectionStatus.Archived)
            throw new InvalidStateTransitionException("Spec section is already archived.");
    }

    private void EnsureNotAlreadyActive()
    {
        if (Status == SpecSectionStatus.Active)
            throw new InvalidStateTransitionException("Spec section is already active.");
    }
}