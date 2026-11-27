namespace SubmittalTracker.Domain.Shared.Exceptions;

public sealed class InvalidStateTransitionException : DomainException
{
    public InvalidStateTransitionException(
        string message,
        IReadOnlyDictionary<string, object?>? context = null)
        : base(message, context)
    {
    }
}