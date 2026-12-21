namespace CollegeERP.Domain.Notifications;

public enum NotificationChannel
{
    InApp = 1,
    Email = 2,
    Sms = 3,
    Push = 4,
    WhatsApp = 5
}

public enum NotificationEventType
{
    AdmissionUpdate = 1,
    FeeReminder = 2,
    AttendanceAlert = 3,
    ExamAnnouncement = 4,
    ResultPublished = 5,
    AssignmentDeadline = 6,
    LeaveApproval = 7,
    LibraryReminder = 8,
    CollegeAnnouncement = 9,
    SystemAlert = 10
}

public enum NotificationDeliveryStatus
{
    Queued = 1,
    Scheduled = 2,
    Processing = 3,
    Delivered = 4,
    Retrying = 5,
    Failed = 6,
    DeadLettered = 7,
    SuppressedByPreference = 8
}

public enum NotificationPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4
}

public enum AutomationJobStatus
{
    Scheduled = 1,
    Running = 2,
    Completed = 3,
    Paused = 4,
    Failed = 5
}
