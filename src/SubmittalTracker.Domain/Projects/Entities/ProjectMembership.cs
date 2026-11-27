using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Projects.Entities;

/// <summary>
/// Records that a user is a member of a project, capturing who added them and when.
/// Owned by <see cref="Project"/>; referenced by ID only from the Users module.
/// </summary>
/// <remarks>
/// A domain entity rather than an EF implicit many-to-many, because the audit
/// payload (<see cref="AddedByUserId"/>, <see cref="AddedAt"/>) is business-meaningful.
/// See ADR-0016.
///
/// Does not inherit <see cref="BaseEntity"/>: identity is the composite key
/// (ProjectId, UserId), not a surrogate Guid, and the entity is insert-only.
/// </remarks>
public sealed class ProjectMembership
{
    // Composite primary key
    public Guid ProjectId { get; private set; }
    public Guid UserId { get; private set; }

    // Audit payload
    public DateTimeOffset AddedAt { get; private set; }
    public Guid AddedByUserId { get; private set; }

    private ProjectMembership()
    {
    }

    internal ProjectMembership(
        Guid projectId,
        Guid userId,
        Guid addedByUserId,
        DateTimeOffset addedAt)
    {
        Guard.NotEmpty(projectId, "Project id");
        Guard.NotEmpty(userId, "User id");
        Guard.NotEmpty(addedByUserId, "Adding user id");

        ProjectId = projectId;
        UserId = userId;
        AddedByUserId = addedByUserId;
        AddedAt = addedAt;
    }
}