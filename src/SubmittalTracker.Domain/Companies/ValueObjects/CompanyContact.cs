using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Shared.ValueObjects;

namespace SubmittalTracker.Domain.Companies.ValueObjects;

/// <summary>
/// Immutable contact record: name, phone number, and email.
/// Each field is independently optional, but at least one must be present.
/// Non-null fields are normalized and validated on creation.
/// </summary>
public sealed record CompanyContact
{
    public const int MaxNameLength = 100;
    public const int MinPhoneDigits = 7;
    public const int MaxPhoneDigits = 15; // E.164 upper limit

    private const char PlusSign = '+';
    private static readonly char[] PhoneSeparators = { ' ', '-', '.', '(', ')' };
    private static readonly char[] AllowedNameSymbols = { ' ', '\'', '-', '.' };

    public string? Name { get; }
    public string? PhoneNumber { get; }
    public Email? Email { get; }

    private CompanyContact(string? name, string? phoneNumber, Email? email)
    {
        Name = name;
        PhoneNumber = phoneNumber;
        Email = email;
    }

    public static CompanyContact Create(string? name, string? phoneNumber, string? email)
    {
        var validName = ValidateName(name);
        var validPhone = ValidatePhoneNumber(phoneNumber);
        var validEmail = ValidateEmail(email);

        if (validName is null && validPhone is null && validEmail is null)
            throw Invalid("At least one contact field (name, phone, or email) must be provided.");

        return new CompanyContact(validName, validPhone, validEmail);
    }

    public bool HasName => Name is not null;
    public bool HasPhoneNumber => PhoneNumber is not null;
    public bool HasEmail => Email is not null;

    public override string ToString()
    {
        var parts = new List<string>(3);
        if (Name is not null) parts.Add(Name);
        if (Email is not null) parts.Add($"<{Email}>");
        if (PhoneNumber is not null) parts.Add(PhoneNumber);
        return parts.Count == 0 ? string.Empty : string.Join(' ', parts);
    }

    // ── Name ─────────────────────────────────────────────────────────

    private static string? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var normalized = name.Trim();

        if (normalized.Length > MaxNameLength)
            throw Invalid($"Contact name must be {MaxNameLength} characters or fewer.");

        if (!normalized.All(IsAllowedNameCharacter))
            throw Invalid("Contact name contains invalid characters.");

        return normalized;
    }

    private static bool IsAllowedNameCharacter(char c) =>
        char.IsLetter(c) || AllowedNameSymbols.Contains(c);

    // ── Phone number ─────────────────────────────────────────────────

    private static string? ValidatePhoneNumber(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return null;

        var normalized = string.Concat(
            phoneNumber.Trim().Where(c => !PhoneSeparators.Contains(c)));

        var digits = normalized.StartsWith(PlusSign) ? normalized[1..] : normalized;

        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
            throw Invalid("Contact phone number may contain only digits, an optional leading '+', and separators.");

        var digitCount = normalized.Count(char.IsAsciiDigit);
        if (digitCount < MinPhoneDigits || digitCount > MaxPhoneDigits)
            throw Invalid($"Contact phone number must have between {MinPhoneDigits} and {MaxPhoneDigits} digits.");

        return normalized;
    }

    // ── Email ────────────────────────────────────────────────────────

    private static Email? ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        // Email.Create validates and normalizes; throws ValueObjectValidationException on invalid input
        return Email.Create(email);
    }

    // ── Shared ───────────────────────────────────────────────────────

    private static ValueObjectValidationException Invalid(string message) =>
        new(message);
}