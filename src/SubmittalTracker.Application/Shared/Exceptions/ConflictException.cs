namespace SubmittalTracker.Application.Shared.Exceptions;

/// <summary>An operation would create a state that conflicts with an existing record.</summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
    public ConflictException(string message, Exception inner) : base(message, inner) { }
}