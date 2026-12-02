using Microsoft.Extensions.Logging;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Submittals.Services;

/// <summary>
/// Return-By concern of <see cref="SubmittalsService"/>: setting a planned Return-By
/// date before submission, and overriding the Return-By date on a submitted revision.
/// </summary>
public sealed partial class SubmittalsService
{
    public async Task SetPlannedReturnByDateAsync(
        Guid submittalId, DateOnly plannedDate, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.SetPlannedReturnByDate(plannedDate);

            _logger.LogInformation(
                "Planned Return-By date set on submittal {SubmittalId} by {ActorUserId}",
                submittalId, actorId);
            return true;
        }, ct);
    }

    public async Task OverrideReturnByDateAsync(
        Guid submittalId, DateOnly newDate, string? reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.ProjectManager);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.OverrideReturnByDate(newDate, reason, actorId, _clock.UtcNow);

            _logger.LogInformation(
                "Return-By date overridden on submittal {SubmittalId} by {ActorUserId}",
                submittalId, actorId);
            return true;
        }, ct);
    }
}