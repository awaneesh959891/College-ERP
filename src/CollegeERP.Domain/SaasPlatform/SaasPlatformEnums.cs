namespace CollegeERP.Domain.SaasPlatform;

public enum SubscriptionInvoiceType
{
    Initial = 0,
    Renewal = 1,
    UpgradeProration = 2,
    Manual = 3
}

public enum SubscriptionInvoiceStatus
{
    Draft = 0,
    Issued = 1,
    Paid = 2,
    PastDue = 3,
    Voided = 4
}

public enum UsageMetricType
{
    ApiCalls = 0,
    WebhookDeliveries = 1,
    StorageMb = 2,
    EmailsSent = 3,
    ReportExports = 4,
    ActiveStudents = 5,
    ActiveUsers = 6
}

public enum OnboardingTaskStatus
{
    Pending = 0,
    Completed = 1,
    Skipped = 2,
    Failed = 3
}

public enum CustomDomainStatus
{
    PendingVerification = 0,
    Verified = 1,
    SslActive = 2,
    Failed = 3
}

public enum OffboardingStatus
{
    Requested = 0,
    ExportingData = 1,
    GracePeriod = 2,
    Deactivated = 3,
    DataPurged = 4,
    Cancelled = 5
}

public enum SaasTicketCategory
{
    Billing = 0,
    Technical = 1,
    CustomDomain = 2,
    DataExport = 3,
    Onboarding = 4,
    FeatureRequest = 5,
    Security = 6
}

public enum SaasTicketPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}

public enum SaasTicketStatus
{
    Open = 0,
    InProgress = 1,
    WaitingOnTenant = 2,
    Resolved = 3,
    Closed = 4
}

public enum AnnouncementSeverity
{
    Info = 0,
    Warning = 1,
    Critical = 2,
    Release = 3
}
