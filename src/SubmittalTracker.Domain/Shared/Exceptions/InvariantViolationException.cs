namespace SubmittalTracker.Domain.Shared.Exceptions;

public sealed class InvariantViolationException : DomainException
{
    public InvariantViolationException(
        string message,
        IReadOnlyDictionary<string, object?>? context = null)
        : base(message, context)
    {
    }
}