namespace CollegeERP.Domain.Reporting;

public enum ReportCategory
{
    Admissions = 0,
    Enrollment = 1,
    Attendance = 2,
    AcademicPerformance = 3,
    ExaminationResults = 4,
    FeeCollection = 5,
    OutstandingDues = 6,
    FacultyWorkload = 7,
    LibraryUsage = 8,
    HostelOccupancy = 9,
    TransportUtilization = 10,
    PlacementStatistics = 11,
    SubscriptionAnalytics = 12
}

public enum ReportExportFormat
{
    Pdf = 0,
    Excel = 1,
    Csv = 2
}

public enum ReportRunStatus
{
    Queued = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3
}

public enum ReportScheduleFrequency
{
    Daily = 0,
    Weekly = 1,
    Monthly = 2
}
