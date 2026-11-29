using SubmittalTracker.Application.Dashboard.Dtos;

namespace SubmittalTracker.Application.Dashboard.Contracts;

public interface IDashboardQueryService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default);
    Task<RemindersDto> GetRemindersAsync(CancellationToken ct = default);
}