namespace SubmittalTracker.Web.Features.Submittals.Details.ViewModels
{
    public sealed class SubmittalActionFlags
    {
        // Draft lifecycle (Submitter)
        public bool CanAddDocument { get; init; }
        public bool CanRemoveDocument { get; init; }
        public bool CanSubmitInitial { get; init; }
        public bool CanWithdraw { get; init; }

        // Deadline management (PM)
        public bool CanSetPlannedReturnByDate { get; init; }
        public bool CanOverrideReturnByDate { get; init; }

        // Review cycle (PM + Reviewer + Submitter)
        public bool CanAssignReviewer { get; init; }
        public bool CanReassignReviewer { get; init; }
        public bool CanRecordDecision { get; init; }
        public bool CanAcknowledge { get; init; }

        // Revision cycle (Submitter)
        public bool CanSubmitNewRevision { get; init; }
        public bool CanAbandon { get; init; }
    }
}
