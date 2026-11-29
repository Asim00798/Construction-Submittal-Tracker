namespace SubmittalTracker.Application.Shared.Exceptions;

/// <summary>An entity referenced by the operation does not exist.</summary>
public sealed class NotFoundException : Exception
{
    public string ResourceType { get; }
    public object ResourceId { get; }

    public NotFoundException(string resourceType, object resourceId)
        : base($"{resourceType} with id '{resourceId}' was not found.")
    {
        ResourceType = resourceType;
        ResourceId = resourceId;
    }

    public NotFoundException(string message) : base(message)
    {
        ResourceType = "Unknown";
        ResourceId = "Unknown";
    }
}