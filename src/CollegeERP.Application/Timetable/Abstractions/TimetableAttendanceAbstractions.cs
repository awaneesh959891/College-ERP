using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Timetable.Dtos;

namespace CollegeERP.Application.Timetable.Abstractions;

public interface ITimetableService
{
    Task<PagedResponse<TimetableScheduleListItemDto>> GetSchedulesAsync(
        TimetableScheduleFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<TimetableScheduleDetailDto> GetScheduleDetailAsync(
        Guid scheduleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<TimetableScheduleDetailDto> CreateScheduleAsync(
        CreateTimetableScheduleRequest request,
        CancellationToken cancellationToken = default);

    Task<TimetableScheduleDetailDto> UpdateScheduleAsync(
        Guid scheduleId,
        UpdateTimetableScheduleRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TimetableConflictDto>> CheckConflictsAsync(
        CheckTimetableConflictsRequest request,
        CancellationToken cancellationToken = default);

    Task<TimetableEntryDto> AddEntryAsync(
        Guid scheduleId,
        UpsertTimetableEntryRequest request,
        CancellationToken cancellationToken = default);

    Task<TimetableEntryDto> UpdateEntryAsync(
        Guid entryId,
        UpsertTimetableEntryRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteEntryAsync(
        Guid entryId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<TimetableScheduleDetailDto> PublishScheduleAsync(
        Guid scheduleId,
        PublishTimetableRequest request,
        CancellationToken cancellationToken = default);

    Task<TimetableScheduleDetailDto> CreateNewDraftVersionAsync(
        Guid scheduleId,
        CreateNewTimetableVersionRequest request,
        CancellationToken cancellationToken = default);

    Task<TimetableScheduleDetailDto> ArchiveScheduleAsync(
        Guid scheduleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyAvailabilitySlotDto>> GetFacultyAvailabilityAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default);

    Task<FacultyAvailabilitySlotDto> UpsertFacultyAvailabilityAsync(
        UpsertFacultyAvailabilityRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteFacultyAvailabilityAsync(
        Guid availabilityId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<TimetableSubstitutionDto> CreateSubstitutionAsync(
        CreateTimetableSubstitutionRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoomAvailabilityDto>> GetRoomAvailabilityAsync(
        Guid? collegeId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        CancellationToken cancellationToken = default);

    Task<ResolvedTimetableViewDto> GetStudentTimetableViewAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default);

    Task<ResolvedTimetableViewDto> GetFacultyTimetableViewAsync(
        Guid? collegeId,
        Guid? facultyMemberId,
        CancellationToken cancellationToken = default);
}

public interface IAttendanceService
{
    Task<IReadOnlyList<AttendanceRuleConfigDto>> GetRulesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<AttendanceRuleConfigDto> UpsertRuleAsync(
        UpsertAttendanceRuleRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<AttendanceSessionListItemDto>> GetSessionsAsync(
        AttendanceSessionFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<AttendanceSessionDetailDto> GetSessionDetailAsync(
        Guid sessionId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<AttendanceSessionDetailDto> CreateManualSessionAsync(
        CreateManualAttendanceSessionRequest request,
        CancellationToken cancellationToken = default);

    Task<AttendanceSessionDetailDto> CreateBulkSessionAsync(
        BulkAttendanceSessionRequest request,
        CancellationToken cancellationToken = default);

    Task<AttendanceSessionDetailDto> UpdateSessionRecordsAsync(
        Guid sessionId,
        UpdateAttendanceSessionRecordsRequest request,
        CancellationToken cancellationToken = default);

    Task<AttendanceSessionDetailDto> ReviewSessionAsync(
        Guid sessionId,
        ReviewAttendanceSessionRequest request,
        CancellationToken cancellationToken = default);

    Task<QrAttendanceSessionDto> GenerateQrCodeAsync(
        Guid sessionId,
        GenerateQrCodeRequest request,
        CancellationToken cancellationToken = default);

    Task<AttendanceSessionDetailDto> CloseQrCodeAsync(
        Guid sessionId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<QrCheckInResultDto> CheckInWithQrAsync(
        QrCheckInRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceCorrectionDto>> GetCorrectionRequestsAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default);

    Task<AttendanceCorrectionDto> SubmitCorrectionRequestAsync(
        SubmitAttendanceCorrectionRequest request,
        CancellationToken cancellationToken = default);

    Task<AttendanceCorrectionDto> ReviewCorrectionRequestAsync(
        Guid correctionId,
        ReviewAttendanceCorrectionRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceShortageAlertDto>> EvaluateShortageAlertsAsync(
        EvaluateShortageAlertsRequest request,
        CancellationToken cancellationToken = default);

    Task<AttendanceShortageAlertDto> AcknowledgeShortageAlertAsync(
        Guid alertId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<int> NotifyParentsForAbsencesAndShortagesAsync(
        Guid? collegeId,
        Guid? sessionId,
        CancellationToken cancellationToken = default);

    Task<AttendanceAnalyticsDto> GetAnalyticsAsync(
        Guid? collegeId,
        DateOnly? fromDate,
        DateOnly? toDate,
        Guid? courseId,
        CancellationToken cancellationToken = default);

    Task<StudentPersonalAttendanceDto> GetMyAttendanceAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default);

    Task<ExcelExportFileDto> ExportAttendanceReportAsync(
        Guid? collegeId,
        DateOnly? fromDate,
        DateOnly? toDate,
        Guid? courseId,
        CancellationToken cancellationToken = default);
}

public interface IBiometricAttendanceGateway
{
    Task<IReadOnlyList<BiometricDeviceDto>> GetDevicesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default);

    Task<BiometricDeviceDto> RegisterDeviceAsync(
        CreateBiometricDeviceRequest request,
        CancellationToken cancellationToken = default);

    Task<BiometricDeviceDto> UpdateDeviceStatusAsync(
        Guid deviceId,
        UpdateBiometricDeviceStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<BiometricIngestionResultDto> IngestPunchesAsync(
        IngestBiometricPunchesRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BiometricPunchLogDto>> GetPunchLogsAsync(
        Guid? collegeId,
        Guid? deviceId,
        CancellationToken cancellationToken = default);
}
