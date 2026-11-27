namespace SubmittalTracker.Domain.Shared.Abstractions;
/// <summary>
/// Base entity class that all domain entities should inherit from. 
/// Provides common properties and functionality for all entities.
/// </summary>
public abstract class BaseEntity : IEquatable<BaseEntity>
{
    /// <summary>
    /// Internal set to prevent external modificatiopn
    /// EF will set this value when the entity is added to the DbContext
    /// </summary>
    
    // Primary Key
    public Guid Id { get;} = Guid.NewGuid();
    // Audit Properties
    public DateTimeOffset CreatedAt { get; internal set; }      // interceptor sets on insert
    public Guid? CreatedByUserId { get; internal set; }          // interceptor sets on insert

    // EF Constructor
    protected BaseEntity() { }

    /// <summary>
    /// Used when comparing two entities of the same type to determine
    /// if they represent the same entity in the database.
    /// </summary>
    public bool Equals(BaseEntity? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (GetType() != other.GetType()) return false;
        return Id == other.Id;
    }

    public override bool Equals(object? obj) => Equals(obj as BaseEntity);
    public override int GetHashCode() => Id.GetHashCode();
}