using SubmittalTracker.Domain.Companies.Enums;
using SubmittalTracker.Domain.Companies.ValueObjects;
using SubmittalTracker.Domain.Shared.Abstractions;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Domain.Companies.Entities;

/// <summary>
/// Represents an external organization (subcontractor, supplier, consultant, etc.)
/// whose work or products a submittal concerns. Tenant-wide reference data.
/// </summary>
public sealed class ResponsibleCompany : BaseEntity
{
    public string Name { get; private set; } = null!;
    public CompanyType Type { get; private set; }
    public CompanyStatus Status { get; private set; }
    public CompanyContact? Contact { get; private set; }
    public string? Notes { get; private set; }

    private ResponsibleCompany()
    {
    }

    private ResponsibleCompany(string name, CompanyType type) : base()
    {
        Name = name;
        Type = type;
        Status = CompanyStatus.Active;
    }

    public static ResponsibleCompany Create(string name, CompanyType type)
    {
        Guard.NotNullOrWhiteSpace(name, 200, "Company name");
        Guard.EnumDefined(type, "company type");

        return new ResponsibleCompany(name.Trim(), type);
    }

    public void UpdateContact(
        string? contactName,
        string? contactPhone,
        string? contactEmail,
        string? notes)
    {
        EnsureActive();

        Contact = HasAnyContactValue(contactName, contactPhone, contactEmail)
            ? CompanyContact.Create(contactName, contactPhone, contactEmail)
            : null;

        Notes = notes?.Trim();
    }

    public void Archive()
    {
        EnsureNotAlreadyArchived();
        Status = CompanyStatus.Archived;
    }

    public void Reactivate()
    {
        EnsureNotAlreadyActive();
        Status = CompanyStatus.Active;
    }

    // ── Guards ──────────────────────────────────────────────────────

    /// <summary>
    /// Archived companies are read-only — all data mutations must reactivate first.
    /// </summary>
    private void EnsureActive()
    {
        if (Status != CompanyStatus.Active)
            throw new InvalidStateTransitionException(
                "Cannot modify an archived company. Reactivate it first.");
    }

    private void EnsureNotAlreadyArchived()
    {
        if (Status == CompanyStatus.Archived)
            throw new InvalidStateTransitionException("Company is already archived.");
    }

    private void EnsureNotAlreadyActive()
    {
        if (Status == CompanyStatus.Active)
            throw new InvalidStateTransitionException("Company is already active.");
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private static bool HasAnyContactValue(string? name, string? phone, string? email) =>
        !string.IsNullOrWhiteSpace(name)
        || !string.IsNullOrWhiteSpace(phone)
        || !string.IsNullOrWhiteSpace(email);
}