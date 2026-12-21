using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Timetable;

namespace CollegeERP.Application.Timetable.Dtos;

public sealed record AttendanceRuleConfigDto(
    Guid Id,
    Guid? CourseId,
    string? CourseName,
    string RuleName,
    decimal MinimumAttendancePercentage,
    decimal WarningThresholdPercentage,
    decimal CriticalThresholdPercentage,
    int LateGraceMinutes,
    decimal LateCountWeight,
    int LateToAbsentConversionCount,
    bool RequireSessionApproval,
    bool AllowQrCheckIn,
    int QrTokenExpiryMinutes,
    bool AutoNotifyParentsOnAbsence,
    bool AutoNotifyParentsOnShortage,
    int CorrectionWindowDays,
    bool IsDefault,
    bool IsActive);

public sealed record UpsertAttendanceRuleRequest(
    Guid? CollegeId,
    Guid? Id,
    Guid? CourseId,
    string RuleName,
    decimal MinimumAttendancePercentage,
    decimal WarningThresholdPercentage,
    decimal CriticalThresholdPercentage,
    int LateGraceMinutes,
    decimal LateCountWeight,
    int LateToAbsentConversionCount,
    bool RequireSessionApproval,
    bool AllowQrCheckIn,
    int QrTokenExpiryMinutes,
    bool AutoNotifyParentsOnAbsence,
    bool AutoNotifyParentsOnShortage,
    int CorrectionWindowDays,
    bool IsDefault,
    bool IsActive = true);

public sealed record AttendanceSessionFilterRequest(
    Guid? CollegeId = null,
    Guid? CourseId = null,
    Guid? SemesterId = null,
    Guid? SubjectId = null,
    Guid? SectionId = null,
    Guid? FacultyMemberId = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    AttendanceCaptureMethod? CaptureMethod = null,
    AttendanceSessionApprovalStatus? ApprovalStatus = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record AttendanceSessionListItemDto(
    Guid Id,
    Guid? TimetableEntryId,
    Guid AcademicYearId,
    Guid SemesterId,
    string SemesterName,
    Guid CourseId,
    string CourseName,
    Guid? SectionId,
    string? SectionName,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    Guid FacultyMemberId,
    string FacultyName,
    Guid? ClassroomId,
    string? RoomLabel,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TopicCovered,
    AttendanceCaptureMethod CaptureMethod,
    AttendanceSessionApprovalStatus ApprovalStatus,
    bool IsQrActive,
    DateTimeOffset? QrExpiresAtUtc,
    int PresentCount,
    int AbsentCount,
    int LateCount,
    int ExcusedCount,
    decimal AttendanceRatePercentage);

public sealed record AttendanceRecordDto(
    Guid Id,
    Guid SessionId,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string? RollNumber,
    Guid? CourseRegistrationId,
    StudentSessionAttendanceStatus Status,
    AttendanceCaptureMethod CaptureMethod,
    DateTimeOffset MarkedAtUtc,
    string MarkedBy,
    int? LateByMinutes,
    string? Remarks,
    bool ParentNotified,
    DateTimeOffset? ParentNotifiedAtUtc);

public sealed record AttendanceSessionDetailDto(
    AttendanceSessionListItemDto Session,
    string? QrCodeToken,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAtUtc,
    string? ApprovalNotes,
    IReadOnlyList<AttendanceRecordDto> Records);

public sealed record AttendanceStudentEntryCommand(
    Guid StudentId,
    StudentSessionAttendanceStatus Status,
    int? LateByMinutes,
    string? Remarks);

public sealed record CreateManualAttendanceSessionRequest(
    Guid? CollegeId,
    Guid? TimetableEntryId,
    Guid AcademicYearId,
    Guid SemesterId,
    Guid CourseId,
    Guid? BranchId,
    Guid? SectionId,
    Guid SubjectId,
    Guid FacultyMemberId,
    Guid? ClassroomId,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TopicCovered,
    IReadOnlyList<AttendanceStudentEntryCommand> Entries);

public sealed record BulkAttendanceSessionRequest(
    Guid? CollegeId,
    Guid? TimetableEntryId,
    Guid AcademicYearId,
    Guid SemesterId,
    Guid CourseId,
    Guid? BranchId,
    Guid? SectionId,
    Guid SubjectId,
    Guid FacultyMemberId,
    Guid? ClassroomId,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TopicCovered,
    StudentSessionAttendanceStatus DefaultStatus,
    IReadOnlyList<AttendanceStudentEntryCommand>? Overrides = null);

public sealed record UpdateAttendanceSessionRecordsRequest(
    Guid? CollegeId,
    IReadOnlyList<AttendanceStudentEntryCommand> Entries);

public sealed record ReviewAttendanceSessionRequest(
    Guid? CollegeId,
    bool Approve,
    string? Notes);

public sealed record GenerateQrCodeRequest(
    Guid? CollegeId,
    int? ExpiryMinutes);

public sealed record QrAttendanceSessionDto(
    Guid SessionId,
    string SubjectName,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string QrCodeToken,
    DateTimeOffset ExpiresAtUtc,
    bool IsQrActive);

public sealed record QrCheckInRequest(
    Guid? CollegeId,
    string QrCodeToken,
    Guid? StudentId = null);

public sealed record QrCheckInResultDto(
    Guid SessionId,
    Guid StudentId,
    string StudentName,
    string SubjectName,
    StudentSessionAttendanceStatus RecordedStatus,
    int? LateByMinutes,
    DateTimeOffset MarkedAtUtc,
    string Message);

public sealed record BiometricDeviceDto(
    Guid Id,
    string DeviceCode,
    string DeviceName,
    BiometricProviderType ProviderType,
    string LocationLabel,
    Guid? ClassroomId,
    string? ClassroomName,
    string? EndpointUrl,
    BiometricSyncStatus Status,
    DateTimeOffset? LastSyncAtUtc,
    string? LastSyncMessage,
    int TotalPunchesProcessed);

public sealed record CreateBiometricDeviceRequest(
    Guid? CollegeId,
    string DeviceCode,
    string DeviceName,
    BiometricProviderType ProviderType,
    string LocationLabel,
    Guid? ClassroomId,
    string? EndpointUrl,
    string? ApiKey);

public sealed record UpdateBiometricDeviceStatusRequest(
    Guid? CollegeId,
    BiometricSyncStatus Status,
    string? Notes);

public sealed record BiometricPunchInputItem(
    string ExternalPunchId,
    string PersonIdentifier,
    DateTimeOffset PunchedAtUtc,
    string Direction = "In");

public sealed record IngestBiometricPunchesRequest(
    Guid? CollegeId,
    Guid DeviceId,
    IReadOnlyList<BiometricPunchInputItem> Punches);

public sealed record BiometricPunchLogDto(
    Guid Id,
    Guid DeviceId,
    string DeviceCode,
    string ExternalPunchId,
    string PersonIdentifier,
    Guid? MatchedStudentId,
    string? MatchedStudentName,
    Guid? MatchedSessionId,
    DateTimeOffset PunchedAtUtc,
    string Direction,
    bool Processed,
    string ProcessingOutcome);

public sealed record BiometricIngestionResultDto(
    Guid DeviceId,
    int ReceivedCount,
    int NewlyProcessedCount,
    int DuplicateSkippedCount,
    int UnmatchedCount,
    IReadOnlyList<BiometricPunchLogDto> Logs);

public sealed record AttendanceCorrectionDto(
    Guid Id,
    Guid SessionId,
    Guid AttendanceRecordId,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string SubjectName,
    DateOnly SessionDate,
    string RequestNumber,
    StudentSessionAttendanceStatus CurrentStatus,
    StudentSessionAttendanceStatus RequestedStatus,
    string Reason,
    string? SupportingNotes,
    string RequestedBy,
    AttendanceCorrectionStatus Status,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc,
    string? ReviewerComments,
    DateTimeOffset CreatedAtUtc);

public sealed record SubmitAttendanceCorrectionRequest(
    Guid? CollegeId,
    Guid AttendanceRecordId,
    StudentSessionAttendanceStatus RequestedStatus,
    string Reason,
    string? SupportingNotes);

public sealed record ReviewAttendanceCorrectionRequest(
    Guid? CollegeId,
    bool Approve,
    string? Comments);

public sealed record AttendanceShortageAlertDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string Email,
    Guid? SubjectId,
    string? SubjectName,
    Guid? SemesterId,
    decimal CurrentPercentage,
    decimal RequiredPercentage,
    ShortageAlertSeverity Severity,
    string Message,
    bool IsAcknowledged,
    bool ParentNotified,
    DateTimeOffset? ParentNotifiedAtUtc,
    DateTimeOffset GeneratedAtUtc);

public sealed record EvaluateShortageAlertsRequest(
    Guid? CollegeId,
    Guid? SemesterId,
    Guid? CourseId,
    bool NotifyParents = true);

public sealed record AttendanceCalendarDayDto(
    DateOnly Date,
    int SessionsCount,
    int PresentCount,
    int LateCount,
    int AbsentCount,
    int ExcusedCount,
    decimal AttendancePercentage);

public sealed record SubjectAttendanceStatDto(
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    int SessionsCount,
    int PresentOrExcusedCount,
    int LateCount,
    int AbsentCount,
    decimal AttendancePercentage);

public sealed record AttendanceAnalyticsDto(
    Guid CollegeId,
    string CollegeName,
    int TotalSessions,
    int ApprovedSessions,
    int PendingApprovalSessions,
    int TotalAttendanceMarks,
    decimal OverallAttendancePercentage,
    int AbsenceMarksCount,
    int LateMarksCount,
    int PendingCorrectionsCount,
    int ActiveShortageAlertsCount,
    int ParentNotificationsSentCount,
    IReadOnlyList<AttendanceCalendarDayDto> CalendarDays,
    IReadOnlyList<SubjectAttendanceStatDto> BySubject,
    IReadOnlyList<AttendanceShortageAlertDto> ShortageAlerts);

public sealed record StudentPersonalAttendanceDto(
    Guid StudentId,
    string StudentIdNumber,
    string FullName,
    decimal OverallAttendancePercentage,
    decimal RequiredMinimumPercentage,
    IReadOnlyList<SubjectAttendanceStatDto> BySubject,
    IReadOnlyList<AttendanceCalendarDayDto> CalendarDays,
    IReadOnlyList<AttendanceRecordDto> RecentRecords,
    IReadOnlyList<AttendanceCorrectionDto> CorrectionRequests,
    IReadOnlyList<AttendanceShortageAlertDto> ShortageAlerts);
