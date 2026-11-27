using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Projects.Entities;

/// <summary>
/// Records that a spec section is selected for a project, capturing who selected it and when.
/// Owned by <see cref="Project"/>; referenced by ID only from the SpecSections module.
/// </summary>
/// <remarks>
/// A domain entity rather than an EF implicit many-to-many, because the audit
/// payload (<see cref="SelectedByUserId"/>, <see cref="SelectedAt"/>) is business-meaningful.
/// See ADR-0016.
///
/// Does not inherit <see cref="BaseEntity"/>: identity is the composite key
/// (ProjectId, SpecSectionId), not a surrogate Guid, and the entity is insert-only.
/// </remarks>
public sealed class ProjectSpecSection
{
    // Composite primary key
    public Guid ProjectId { get; private set; }
    public Guid SpecSectionId { get; private set; }

    // Audit payload
    public DateTimeOffset SelectedAt { get; private set; }
    public Guid SelectedByUserId { get; private set; }

    private ProjectSpecSection()
    {}

    internal ProjectSpecSection(
        Guid projectId,
        Guid specSectionId,
        Guid selectedByUserId,
        DateTimeOffset selectedAt)
    {
        Guard.NotEmpty(projectId, "Project id");
        Guard.NotEmpty(specSectionId, "Spec section id");
        Guard.NotEmpty(selectedByUserId, "Selecting user id");

        ProjectId = projectId;
        SpecSectionId = specSectionId;
        SelectedByUserId = selectedByUserId;
        SelectedAt = selectedAt;
    }
}