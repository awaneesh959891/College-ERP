namespace CollegeERP.Domain.Timetable;

public enum TimetableStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2
}

public enum TimetableSlotKind
{
    Lecture = 0,
    Lab = 1,
    Tutorial = 2,
    Practical = 3,
    Seminar = 4,
    Break = 5
}

public enum TimetableChangeType
{
    SlotAdded = 0,
    SlotUpdated = 1,
    SlotRemoved = 2,
    RoomChanged = 3,
    SubstituteAssigned = 4,
    Published = 5,
    VersionCreated = 6
}

public enum AttendanceCaptureMethod
{
    Manual = 0,
    Bulk = 1,
    QrCode = 2,
    Biometric = 3
}

public enum AttendanceSessionApprovalStatus
{
    PendingApproval = 0,
    Approved = 1,
    Rejected = 2,
    Locked = 3
}

public enum AttendanceCorrectionStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public enum ShortageAlertSeverity
{
    Warning = 0,
    Critical = 1,
    DebarmentRisk = 2
}

public enum BiometricProviderType
{
    ZKTeco = 0,
    Hikvision = 1,
    Suprema = 2,
    GenericWebhook = 3
}

public enum BiometricSyncStatus
{
    Active = 0,
    Paused = 1,
    Error = 2
}
