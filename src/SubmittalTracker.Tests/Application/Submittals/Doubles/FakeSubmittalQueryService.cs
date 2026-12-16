using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;

namespace SubmittalTracker.Tests.Application.Submittals.Doubles;

/// <summary>
/// Query fake. Defaults to "no matching submittals" and "no reviewer
/// assignments" — the two CROSS-rule queries default to false so tests that
/// don't care about them don't need to seed.
/// </summary>
public sealed class FakeSubmittalQueryService : ISubmittalQueryService
{
    private readonly Dictionary<Guid, SubmittalDetailsDto> _submittals = new();
    private readonly Dictionary<Guid, bool> _hasNonTerminalByProject = new();
    private readonly Dictionary<Guid, bool> _hasNonTerminalByCompany = new();
    private readonly HashSet<Guid> _assignedReviewerIds = new();
    private readonly HashSet<(Guid ProjectId, Guid SpecSectionId)> _referencedSections = new();

    public void Seed(SubmittalDetailsDto submittal) => _submittals[submittal.SubmittalId] = submittal;

    public void SeedNonTerminalForProject(Guid projectId, bool hasNonTerminal = true)
        => _hasNonTerminalByProject[projectId] = hasNonTerminal;

    public void SeedNonTerminalForCompany(Guid companyId, bool hasNonTerminal = true)
        => _hasNonTerminalByCompany[companyId] = hasNonTerminal;

    public void SeedAssignedReviewer(Guid userId)
        => _assignedReviewerIds.Add(userId);

    public void SeedReferencedSpecSection(Guid projectId, Guid specSectionId)
        => _referencedSections.Add((projectId, specSectionId));

    public Task<PagedResult<SubmittalListItemDto>> ListAsync(
        SubmittalListFilter filter, int page, int pageSize, CancellationToken ct = default)
        => Task.FromResult(PagedResult<SubmittalListItemDto>.Empty(page, pageSize));

    public Task<SubmittalDetailsDto?> GetByIdAsync(Guid submittalId, CancellationToken ct = default)
        => Task.FromResult(_submittals.GetValueOrDefault(submittalId));

    public Task<IReadOnlyList<SubmittalAuditEntryDto>> GetAuditHistoryAsync(
        Guid submittalId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<SubmittalAuditEntryDto>>(Array.Empty<SubmittalAuditEntryDto>());

    public Task<bool> HasNonTerminalSubmittalsAsync(Guid projectId, CancellationToken ct = default)
        => Task.FromResult(_hasNonTerminalByProject.GetValueOrDefault(projectId));

    public Task<bool> HasNonTerminalSubmittalsForCompanyAsync(Guid companyId, CancellationToken ct = default)
        => Task.FromResult(_hasNonTerminalByCompany.GetValueOrDefault(companyId));

    public Task<bool> IsAssignedReviewerOnAnyUnderReviewSubmittalAsync(Guid userId, CancellationToken ct = default)
        => Task.FromResult(_assignedReviewerIds.Contains(userId));

    public Task<bool> IsSpecSectionReferencedInProjectAsync(
        Guid projectId, Guid specSectionId, CancellationToken ct = default)
        => Task.FromResult(_referencedSections.Contains((projectId, specSectionId)));
}