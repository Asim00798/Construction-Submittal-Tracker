using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Domain.Users.Entities;

/// <summary>
/// Represents a user within the application.
/// </summary>
public sealed class User : BaseEntity
{
    public Email Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public UserStatus Status { get; private set; }
    public DateTimeOffset? DeactivatedAt { get; private set; }

    private User()
    {}

    private User(
        Email email,
        string displayName,
        UserRole role) : base()
    {
        Email = email;
        DisplayName = displayName;
        Role = role;
        Status = UserStatus.Active;
    }

    // ── Factory Methods ─────────────────────────────────────────────

    public static User Create(
        string email,
        string displayName,
        UserRole role)
    {
        Guard.NotNullOrWhiteSpace(displayName, 100, "Display name");
        Guard.EnumDefined(role, "role");

        return new User(Email.Create(email),displayName.Trim(),role);
    }

    // ── Business Operations ─────────────────────────────────────────

    public void Deactivate(DateTimeOffset at)
    {
        EnsureNotAlreadyDeactivated();

        Status = UserStatus.Deactivated;
        DeactivatedAt = at;
    }

    public void Reactivate()
    {
        EnsureNotAlreadyActive();

        Status = UserStatus.Active;
        DeactivatedAt = null;
    }

    // ── Business Rule Guards ────────────────────────────────────────

    /// <summary>
    /// A deactivated user cannot be deactivated again.
    /// </summary>
    private void EnsureNotAlreadyDeactivated()
    {
        if (Status == UserStatus.Deactivated)
            throw new InvalidStateTransitionException(
                "User is already deactivated.");
    }

    /// <summary>
    /// An active user cannot be reactivated.
    /// </summary>
    private void EnsureNotAlreadyActive()
    {
        if (Status == UserStatus.Active)
            throw new InvalidStateTransitionException(
                "User is already active.");
    }
}