namespace CollegeERP.Domain.Admissions;

public enum AdmissionStage
{
    Draft = 0,
    Submitted = 1,
    Verification = 2,
    EligibilityReview = 3,
    MeritSelection = 4,
    CounselingScheduled = 5,
    SeatAllocated = 6,
    Waitlisted = 7,
    Approved = 8,
    OfferIssued = 9,
    FeePaid = 10,
    Enrolled = 11,
    Rejected = 12,
    Withdrawn = 13
}

public enum ReservationCategory
{
    General = 0,
    OBC = 1,
    SC = 2,
    ST = 3,
    EWS = 4,
    Management = 5,
    NRI = 6,
    PWD = 7
}

public enum AdmissionDocumentStatus
{
    Pending = 0,
    Verified = 1,
    Rejected = 2,
    ResubmissionRequired = 3
}

public enum PaymentPurpose
{
    ApplicationFee = 0,
    AdmissionFee = 1,
    SeatAcceptanceFee = 2
}

public enum AdmissionPaymentStatus
{
    Pending = 0,
    Paid = 1,
    Failed = 2,
    Refunded = 3
}

public enum EntranceExamStatus
{
    Scheduled = 0,
    Completed = 1,
    ResultsPublished = 2,
    Cancelled = 3
}

public enum CounselingSessionStatus
{
    Open = 0,
    Full = 1,
    Completed = 2,
    Cancelled = 3
}

public enum SeatAllocationStatus
{
    Allocated = 0,
    Waitlisted = 1,
    Confirmed = 2,
    Promoted = 3,
    Expired = 4,
    Revoked = 5
}

public enum OfferLetterStatus
{
    Issued = 0,
    Accepted = 1,
    Declined = 2,
    Expired = 3,
    Revoked = 4
}
