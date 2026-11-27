namespace SubmittalTracker.Domain.Shared.Exceptions;

public abstract class DomainException : Exception
{
    public IReadOnlyDictionary<string, object?> Context { get; }

    protected DomainException(
        string message,
        IReadOnlyDictionary<string, object?>? context = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Context = context ?? new Dictionary<string, object?>();
    }
}