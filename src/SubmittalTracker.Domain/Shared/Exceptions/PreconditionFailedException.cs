namespace SubmittalTracker.Domain.Shared.Exceptions;
/// <summary>
/// A domain exception raised when
/// an operation is invoked in a state or context
/// where it cannot be applied.
/// </summary>
public sealed class PreconditionFailedException : DomainException
{
    public PreconditionFailedException(
        string message,
        IReadOnlyDictionary<string, object?>? context = null)
        : base(message, context)
    {
    }
}