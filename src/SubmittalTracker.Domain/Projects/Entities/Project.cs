using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Projects.Entities;

/// <summary>
/// Aggregate root for a construction project. Owns the project's spec-section
/// selections and membership list. Identity and metadata are immutable except
/// for the review period, status, and collection members.
/// </summary>
public sealed class Project : BaseEntity
{
    private readonly List<ProjectSpecSection> _specSections = new();
    private readonly List<ProjectMembership> _memberships = new();

    public string Number { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public int DefaultReviewPeriodDays { get; private set; }
    public ProjectStatus Status { get; private set; }

    public IReadOnlyCollection<ProjectSpecSection> SpecSections => _specSections;
    public IReadOnlyCollection<ProjectMembership> Memberships => _memberships;

    private Project()
    {
    }

    private Project(
        string number,
        string name,
        int defaultReviewPeriodDays) : base()
    {
        Number = number;
        Name = name;
        DefaultReviewPeriodDays = defaultReviewPeriodDays;
        Status = ProjectStatus.Active;
    }

    public static Project Create(string number, string name, int defaultReviewPeriodDays)
    {
        Guard.NotNullOrWhiteSpace(number, 50, "Project number");
        Guard.NotNullOrWhiteSpace(name, 200, "Project name");
        Guard.GreaterThanOrEqual(defaultReviewPeriodDays, 1, "Default review period");

        return new Project(number.Trim(), name.Trim(), defaultReviewPeriodDays);
    }

    public void ChangeDefaultReviewPeriod(int newDays)
    {
        EnsureActive();
        Guard.GreaterThanOrEqual(newDays, 1, "Default review period");

        DefaultReviewPeriodDays = newDays;
    }

    public void SelectSpecSection(Guid specSectionId, Guid byUserId, DateTimeOffset at)
    {
        EnsureActive();

        if (_specSections.Any(s => s.SpecSectionId == specSectionId))
            return;

        _specSections.Add(new ProjectSpecSection(Id, specSectionId, byUserId, at));
    }

    public void DeselectSpecSection(Guid specSectionId)
    {
        EnsureActive();

        var entry = _specSections.FirstOrDefault(s => s.SpecSectionId == specSectionId);
        if (entry is null)
            return;

        _specSections.Remove(entry);
    }

    public void AddMember(Guid userId, Guid byUserId, DateTimeOffset at)
    {
        EnsureActive();

        if (_memberships.Any(m => m.UserId == userId))
            return;

        _memberships.Add(new ProjectMembership(Id, userId, byUserId, at));
    }

    public void RemoveMember(Guid userId)
    {
        EnsureActive();

        var entry = _memberships.FirstOrDefault(m => m.UserId == userId);
        if (entry is null)
            return;

        _memberships.Remove(entry);
    }

    public void Archive()
    {
        EnsureNotAlreadyArchived();
        Status = ProjectStatus.Archived;
    }

    public void Reactivate()
    {
        EnsureNotAlreadyActive();
        Status = ProjectStatus.Active;
    }

    // ── Guards ────────────────────────────────────────────────────-

    /// <summary>
    /// Archived projects are read-only — all data mutations (review period,
    /// spec-section selection, membership) must reactivate first.
    /// </summary>
    private void EnsureActive()
    {
        if (Status != ProjectStatus.Active)
            throw new InvalidStateTransitionException(
                "Cannot modify an archived project. Reactivate it first.");
    }

    private void EnsureNotAlreadyArchived()
    {
        if (Status == ProjectStatus.Archived)
            throw new InvalidStateTransitionException("Project is already archived.");
    }

    private void EnsureNotAlreadyActive()
    {
        if (Status == ProjectStatus.Active)
            throw new InvalidStateTransitionException("Project is already active.");
    }
}