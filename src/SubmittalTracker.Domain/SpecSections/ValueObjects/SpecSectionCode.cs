using System.Text.RegularExpressions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.SpecSections.ValueObjects;

/// <summary>
/// CSI specification code (e.g. "03 30 00"). Immutable value object.
/// Format is enforced at construction; invalid instances cannot exist.
/// </summary>
public sealed record SpecSectionCode
{
    private static readonly Regex Pattern =
        new(@"^\d{2} \d{2} \d{2}$", RegexOptions.Compiled);

    public string Code { get; }

    private SpecSectionCode(string code) => Code = code;

    /// <summary>
    /// The only way to construct a <see cref="SpecSectionCode"/>.
    /// Normalizes whitespace and enforces the XX XX XX format.
    /// </summary>
    public static SpecSectionCode Create(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ValueObjectValidationException("Spec section code is required.");

        var normalized = Normalize(code);
        if (!Pattern.IsMatch(normalized))
            throw new ValueObjectValidationException(
                $"Spec section code '{code}' is invalid. Expected format: 'XX XX XX'.");

        return new SpecSectionCode(normalized);
    }

    private static string Normalize(string input) =>
        string.Join(' ', input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public override string ToString() => Code;
}