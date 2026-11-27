using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.SpecSections.ValueObjects;

namespace SubmittalTracker.Domain.Submittals.ValueObjects;

/// <summary>
/// Human-readable submittal identifier: SpecSectionCode + sequence.
/// Renders as "<Code>-<Sequence:D3>" (e.g. "03 30 00-001").
/// </summary>
public sealed record SubmittalNumber
{
    public SpecSectionCode SpecSectionCode { get; }
    public int Sequence { get; }

    private SubmittalNumber(SpecSectionCode specSectionCode, int sequence)
    {
        SpecSectionCode = specSectionCode;
        Sequence = sequence;
    }

    public static SubmittalNumber Create(SpecSectionCode specSectionCode, int sequence)
    {
        if (specSectionCode is null)
            throw new ValueObjectValidationException("Spec section code is required.");
        if (sequence < 1)
            throw new ValueObjectValidationException("Submittal sequence must be >= 1.");

        return new SubmittalNumber(specSectionCode, sequence);
    }

    public override string ToString() => $"{SpecSectionCode.Code}-{Sequence:D3}";
}