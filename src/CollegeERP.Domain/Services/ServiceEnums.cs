namespace CollegeERP.Domain.Services;

public enum ParentMeetingStatus
{
    Requested = 0,
    Confirmed = 1,
    Rescheduled = 2,
    Completed = 3,
    Cancelled = 4
}

public enum ParentCommunicationStatus
{
    Open = 0,
    Replied = 1,
    Resolved = 2
}

public enum StudentServiceType
{
    BonafideCertificate = 0,
    TransferCertificate = 1,
    MigrationCertificate = 2,
    NoDuesClearance = 3,
    DocumentVerification = 4
}

public enum ServiceRequestStatus
{
    Submitted = 0,
    InReview = 1,
    Approved = 2,
    Rejected = 3,
    Completed = 4,
    Cancelled = 5
}

public enum ApprovalStepDecision
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    ReturnedForClarification = 3
}

public enum GrievanceCategory
{
    Academic = 0,
    Examination = 1,
    FinanceAndFees = 2,
    Hostel = 3,
    Transport = 4,
    HarassmentOrConduct = 5,
    Infrastructure = 6,
    Other = 7
}

public enum GrievancePriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}

public enum GrievanceStatus
{
    Open = 0,
    UnderInvestigation = 1,
    Escalated = 2,
    Resolved = 3,
    Closed = 4
}

public enum HelpdeskTicketCategory
{
    ItSupport = 0,
    PortalAccess = 1,
    IdCard = 2,
    Certificates = 3,
    FeesAndBilling = 4,
    Library = 5,
    General = 6
}

public enum HelpdeskTicketStatus
{
    Open = 0,
    InProgress = 1,
    WaitingOnStudent = 2,
    Resolved = 3,
    Closed = 4
}

public enum DocumentVerificationStatus
{
    Pending = 0,
    Verified = 1,
    Rejected = 2
}
