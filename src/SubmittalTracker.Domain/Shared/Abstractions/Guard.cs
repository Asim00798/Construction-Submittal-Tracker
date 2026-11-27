using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Shared.Abstractions;

/// <summary>
/// Generic input guards used by domain factories and constructors.
/// Not business rules — those live as private helpers on the entity.
/// </summary>
internal static class Guard
{
    public static void NotNullOrWhiteSpace(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvariantViolationException($"{fieldName} is required.");
        if (value.Length > maxLength)
            throw new InvariantViolationException(
                $"{fieldName} must be {maxLength} characters or fewer.");
    }

    public static void NotNull(object? value, string fieldName)
    {
        if (value is null)
            throw new InvariantViolationException($"{fieldName} is required.");
    }

    public static void NotEmpty(Guid value, string fieldName)
    {
        if (value == Guid.Empty)
            throw new InvariantViolationException($"{fieldName} is required.");
    }

    public static void EnumDefined<TEnum>(TEnum value, string fieldName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new InvariantViolationException($"Invalid {fieldName}: {value}.");
    }

    public static void GreaterThanOrEqual(int value, int minimum, string fieldName)
    {
        if (value < minimum)
            throw new InvariantViolationException(
                $"{fieldName} must be at least {minimum}.");
    }
}