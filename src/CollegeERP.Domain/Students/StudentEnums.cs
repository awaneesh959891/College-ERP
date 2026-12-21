namespace CollegeERP.Domain.Students;

public enum StudentStatus
{
    Active = 0,
    OnLeave = 1,
    Suspended = 2,
    Withdrawn = 3,
    TransferredOut = 4,
    Alumni = 5
}

public enum StudentGender
{
    Unspecified = 0,
    Female = 1,
    Male = 2,
    NonBinary = 3,
    PreferNotToSay = 4
}

public enum GuardianRelationship
{
    Father = 0,
    Mother = 1,
    LegalGuardian = 2,
    Spouse = 3,
    Sibling = 4,
    Other = 5
}

public enum StudentDocumentStatus
{
    Pending = 0,
    Verified = 1,
    Rejected = 2,
    Expired = 3
}

public enum IdCardStatus
{
    Active = 0,
    Reissued = 1,
    Lost = 2,
    Revoked = 3,
    Expired = 4
}

public enum RegistrationStatus
{
    Pending = 0,
    Registered = 1,
    Approved = 2,
    Dropped = 3,
    Completed = 4
}

public enum LifecycleActionType
{
    Enrolled = 0,
    Promoted = 1,
    BranchTransferred = 2,
    CollegeTransferred = 3,
    Suspended = 4,
    Reinstated = 5,
    Withdrawn = 6,
    AlumniConverted = 7,
    SectionChanged = 8
}

public enum DisciplinarySeverity
{
    Minor = 0,
    Moderate = 1,
    Major = 2,
    Critical = 3
}

public enum DisciplinaryStatus
{
    Open = 0,
    UnderInvestigation = 1,
    ActionTaken = 2,
    Resolved = 3,
    Appealed = 4,
    Dismissed = 5
}

public enum StudentRequestCategory
{
    BonafideCertificate = 0,
    TransferCertificate = 1,
    Transcript = 2,
    IdCardReissue = 3,
    BranchTransfer = 4,
    LeaveOfAbsence = 5,
    FeeInstallment = 6,
    HostelOrTransport = 7,
    AcademicSupport = 8,
    GeneralSupport = 9
}

public enum StudentRequestPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}

public enum StudentRequestStatus
{
    Submitted = 0,
    InReview = 1,
    Approved = 2,
    Completed = 3,
    Rejected = 4,
    Cancelled = 5
}

public enum CertificateType
{
    Bonafide = 0,
    TransferCertificate = 1,
    CharacterCertificate = 2,
    StudyCertificate = 3,
    ProvisionalDegree = 4,
    CourseCompletion = 5,
    MigrationCertificate = 6,
    Custom = 7
}

public enum CertificateStatus
{
    Issued = 0,
    Revoked = 1
}

public enum CommunicationChannel
{
    Email = 0,
    Sms = 1,
    PortalNotification = 2,
    InPerson = 3,
    Phone = 4
}

public enum StudentFeeStatus
{
    Pending = 0,
    PartiallyPaid = 1,
    Paid = 2,
    Overdue = 3,
    Waived = 4
}

public enum AssignmentSubmissionStatus
{
    Assigned = 0,
    Submitted = 1,
    Graded = 2,
    Late = 3,
    Missing = 4
}

public enum LibraryLoanStatus
{
    Issued = 0,
    Returned = 1,
    Overdue = 2,
    Lost = 3
}
