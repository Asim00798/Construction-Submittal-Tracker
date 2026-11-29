using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Dashboard.Dtos;

public sealed record DashboardSummaryDto
{
    public Guid CurrentUserId { get; init; }
    public UserRole CurrentRole { get; init; }
}