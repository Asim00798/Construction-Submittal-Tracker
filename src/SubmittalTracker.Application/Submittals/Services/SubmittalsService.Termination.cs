using Microsoft.Extensions.Logging;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Application.Submittals.Services;

/// <summary>
/// Voluntary-termination concern of <see cref="SubmittalsService"/>: withdrawal
/// from Draft and abandonment from RevisionRequired.
/// </summary>
public sealed partial class SubmittalsService
{
    public async Task WithdrawAsync(Guid submittalId, string reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.Withdraw(reason, actorId, _clock.UtcNow);

            _logger.LogInformation(
                "Submittal {SubmittalId} withdrawn by {ActorUserId}", submittalId, actorId);
            return true;
        }, ct);
    }

    public async Task AbandonAsync(Guid submittalId, string reason, CancellationToken ct = default)
    {
        EnsureInRole(UserRole.Submitter);

        await _uow.ExecuteInTransactionAsync(async innerCt =>
        {
            var submittal = await LoadSubmittalAsync(submittalId, innerCt);

            // CROSS-010
            var actorId = await EnsureCallerIsProjectMemberAsync(submittal.ProjectId, innerCt);

            submittal.Abandon(reason, actorId, _clock.UtcNow);

            _logger.LogInformation(
                "Submittal {SubmittalId} abandoned by {ActorUserId}", submittalId, actorId);
            return true;
        }, ct);
    }
}