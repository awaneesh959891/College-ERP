namespace CollegeERP.Domain.Placement;

public enum CompanyTier
{
    Dream = 1,
    Tier1 = 2,
    Tier2 = 3,
    Startup = 4,
    PublicSector = 5
}

public enum CompanyStatus
{
    PendingVerification = 1,
    Approved = 2,
    Suspended = 3
}

public enum OpportunityType
{
    FullTime = 1,
    Internship = 2,
    InternshipToPrePlacement = 3
}

public enum PlacementDriveStatus
{
    Draft = 1,
    Open = 2,
    InProgress = 3,
    Completed = 4,
    Closed = 5
}

public enum PlacementApplicationStatus
{
    Applied = 1,
    Shortlisted = 2,
    Interviewing = 3,
    Selected = 4,
    Rejected = 5,
    Withdrawn = 6
}

public enum InterviewMode
{
    InPerson = 1,
    VideoCall = 2,
    Phone = 3,
    TechnicalAssessment = 4
}

public enum InterviewStatus
{
    Scheduled = 1,
    Completed = 2,
    Cancelled = 3,
    NoShow = 4
}

public enum InterviewOutcome
{
    Pending = 1,
    Passed = 2,
    Failed = 3,
    OnHold = 4
}

public enum OfferLetterStatus
{
    Issued = 1,
    Accepted = 2,
    Declined = 3,
    Revoked = 4,
    Expired = 5
}

public enum InternshipStatus
{
    Active = 1,
    Completed = 2,
    ConvertedToFullTime = 3,
    Terminated = 4
}
