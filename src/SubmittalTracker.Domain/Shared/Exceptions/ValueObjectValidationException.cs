namespace SubmittalTracker.Domain.Shared.Exceptions;

public sealed class ValueObjectValidationException : DomainException
{
    public ValueObjectValidationException(
        string message,
        IReadOnlyDictionary<string, object?>? context = null)
        : base(message, context)
    {
    }
}