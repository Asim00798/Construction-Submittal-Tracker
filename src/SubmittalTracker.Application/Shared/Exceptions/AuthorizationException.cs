namespace SubmittalTracker.Application.Shared.Exceptions;

/// <summary>The current user is not permitted to perform this operation.</summary>
public sealed class AuthorizationException : Exception
{
    public AuthorizationException(string message) : base(message) { }
}