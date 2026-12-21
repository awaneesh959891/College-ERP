namespace CollegeERP.Domain.Tenancy;

public enum CollegeStatus
{
    PendingApproval = 0,
    Onboarding = 1,
    Active = 2,
    Inactive = 3,
    Suspended = 4,
    Rejected = 5
}

public enum SubscriptionStatus
{
    Trial = 0,
    Active = 1,
    PastDue = 2,
    GracePeriod = 3,
    Suspended = 4,
    Cancelled = 5,
    Expired = 6
}

public enum BillingCycle
{
    Monthly = 0,
    Quarterly = 1,
    Annual = 2
}

public enum AcademicSystemType
{
    Semester = 0,
    Trimester = 1,
    Annual = 2,
    Quarter = 3
}

public enum GradingScaleType
{
    Gpa4 = 0,
    Cgpa10 = 1,
    Percentage = 2,
    LetterGrade = 3
}

public enum DataExportStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3
}

public enum UsageResourceType
{
    Campuses = 0,
    Users = 1,
    Students = 2,
    Faculty = 3,
    StorageMb = 4
}
