using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Submittals.Dtos;

namespace SubmittalTracker.Application.Submittals.Contracts;

public interface ISubmittalQueryService
{
    Task<PagedResult<SubmittalListItemDto>> ListAsync(
        SubmittalListFilter filter, int page, int pageSize, CancellationToken ct = default);

    Task<SubmittalDetailsDto?> GetByIdAsync(Guid submittalId, CancellationToken ct = default);

    Task<IReadOnlyList<SubmittalAuditEntryDto>> GetAuditHistoryAsync(
        Guid submittalId, CancellationToken ct = default);

    // CROSS-rule enforcement queries (invoked by other modules)

    /// <summary>CROSS-009</summary>
    Task<bool> HasNonTerminalSubmittalsAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>CROSS-007</summary>
    Task<bool> HasNonTerminalSubmittalsForCompanyAsync(Guid companyId, CancellationToken ct = default);

    /// <summary>CROSS-008</summary>
    Task<bool> IsAssignedReviewerOnAnyUnderReviewSubmittalAsync(Guid userId, CancellationToken ct = default);

    /// <summary>CROSS-005 — true if any submittal in the project references the spec section.</summary>
    Task<bool> IsSpecSectionReferencedInProjectAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct = default);
}