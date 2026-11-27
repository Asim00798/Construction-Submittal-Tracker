namespace SubmittalTracker.Domain.Submittals.Enums;

public enum SubmittalStatus
{
    Draft = 0,
    Submitted = 1,
    UnderReview = 2,
    Approved = 3,
    AwaitingAcknowledgement = 4,
    Closed = 5,
    RevisionRequired = 6,
    Rejected = 7,
    Withdrawn = 8,
    Abandoned = 9
}