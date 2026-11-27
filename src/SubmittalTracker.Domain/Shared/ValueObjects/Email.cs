using SubmittalTracker.Domain.Shared.Exceptions;
using System.Runtime.CompilerServices;

namespace SubmittalTracker.Domain.Shared.ValueObjects;

/// <summary>
/// Immutable, self-validating email address.
/// Normalized on creation (trimmed, lower-cased), so equality is value-based.
/// </summary>
public sealed record Email
{
    public const int MaxLength = 254;
    public const int MaxLocalPartLength = 64;

    private const char AtSign = '@';
    private const char Dot = '.';
    private const char Hyphen = '-';

    public string Value { get; }

    private Email(string value) => Value = value;

    public string LocalPart => Value[..Value.IndexOf(AtSign)];
    public string Domain => Value[(Value.IndexOf(AtSign) + 1)..];

    public static Email Create(string? value)
    {
        EnsureProvided(value);

        var normalized = Normalize(value!);

        EnsureValidLength(normalized);
        EnsureNoWhitespace(normalized);

        var (localPart, domain) = SplitAtSign(normalized);

        EnsureValidLocalPart(localPart);
        EnsureValidDomain(domain);

        return new Email(normalized);
    }

    public override string ToString() => Value;

    // ── Normalization ────────────────────────────────────────────────

    private static string Normalize(string value) =>
        value.Trim().ToLowerInvariant();

    // ── Whole-address rules ──────────────────────────────────────────

    private static void EnsureProvided(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw Invalid("Email is required.");
    }

    private static void EnsureValidLength(string email)
    {
        if (email.Length > MaxLength)
            throw Invalid($"Email must be {MaxLength} characters or fewer.");
    }

    private static void EnsureNoWhitespace(string email)
    {
        if (email.Any(char.IsWhiteSpace))
            throw Invalid("Email must not contain whitespace.");
    }

    private static (string LocalPart, string Domain) SplitAtSign(string email)
    {
        var at = email.IndexOf(AtSign);

        if (at <= 0 || at != email.LastIndexOf(AtSign))
            throw Invalid("Email must contain exactly one '@' with text before it.");

        return (email[..at], email[(at + 1)..]);
    }

    // ── Local part rules ─────────────────────────────────────────────

    private static void EnsureValidLocalPart(string localPart)
    {
        if (localPart.Length > MaxLocalPartLength)
            throw Invalid($"Email local part must be {MaxLocalPartLength} characters or fewer.");

        if (HasMisplacedDots(localPart))
            throw Invalid("Email local part has misplaced dots.");
    }

    // ── Domain rules ─────────────────────────────────────────────────

    private static void EnsureValidDomain(string domain)
    {
        var isValid =
            domain.Length > 0 &&
            domain.Contains(Dot) &&
            !HasMisplacedDots(domain) &&
            !domain.StartsWith(Hyphen) &&
            !domain.EndsWith(Hyphen);

        if (!isValid)
            throw Invalid("Email domain is invalid.");
    }

    // ── Shared helpers ───────────────────────────────────────────────

    private static bool HasMisplacedDots(string part) =>
        part.StartsWith(Dot) || part.EndsWith(Dot) || part.Contains("..");

    private static ValueObjectValidationException Invalid(string message) =>
        new(message);
}