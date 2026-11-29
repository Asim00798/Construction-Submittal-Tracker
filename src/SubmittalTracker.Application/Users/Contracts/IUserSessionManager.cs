namespace SubmittalTracker.Application.Users.Contracts;

/// <summary>
/// Manages the user's authentication session lifecycle: sign in, sign out, and
/// forced invalidation of all active sessions. Distinct from
/// <see cref="IUserProvisioningService"/>, which owns one-time account creation.
/// <para>
/// Invalidation semantics depend on the implementation. The cookie-based
/// implementation rotates the user's Identity security stamp, causing every
/// active cookie to fail validation on its next request after
/// <c>SecurityStampValidatorOptions.ValidationInterval</c> elapses (5 minutes
/// in this deployment).
/// </para>
/// </summary>
public interface IUserSessionManager
{
    /// <summary>
    /// Ends the current HTTP session (sign out). Clears the auth cookie for the
    /// caller only. No effect on the user's other sessions.
    /// </summary>
    Task SignOutAsync();

    /// <summary>
    /// Terminates all sessions for the given user. Used when a security-relevant
    /// operation must not be observed by an already-signed-in client —
    /// deactivation is the primary caller. Idempotent: safe to call when the user
    /// has no active sessions or does not exist in the Identity store.
    /// </summary>
    Task InvalidateAllAsync(Guid userId, CancellationToken ct = default);
}