using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Timetable.Abstractions;
using CollegeERP.Application.Timetable.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/attendance")]
[Produces("application/json", "application/problem+json")]
public sealed class AttendanceController(
    IAttendanceService attendanceService,
    IBiometricAttendanceGateway biometricGateway) : ControllerBase
{
    [HttpGet("rules")]
    [HasPermission(Permissions.Attendance.Read)]
    [ProducesResponseType<IReadOnlyList<AttendanceRuleConfigDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AttendanceRuleConfigDto>>> GetRules(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.GetRulesAsync(collegeId, cancellationToken));

    [HttpPost("rules")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<AttendanceRuleConfigDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceRuleConfigDto>> UpsertRule(
        [FromBody] UpsertAttendanceRuleRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.UpsertRuleAsync(request, cancellationToken));

    [HttpGet("sessions")]
    [HasPermission(Permissions.Attendance.Read)]
    [ProducesResponseType<PagedResponse<AttendanceSessionListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AttendanceSessionListItemDto>>> GetSessions(
        [FromQuery] AttendanceSessionFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.GetSessionsAsync(request, cancellationToken));

    [HttpGet("sessions/{sessionId:guid}")]
    [HasPermission(Permissions.Attendance.Read)]
    [ProducesResponseType<AttendanceSessionDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceSessionDetailDto>> GetSessionDetail(
        Guid sessionId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.GetSessionDetailAsync(sessionId, collegeId, cancellationToken));

    [HttpPost("sessions/manual")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<AttendanceSessionDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AttendanceSessionDetailDto>> CreateManualSession(
        [FromBody] CreateManualAttendanceSessionRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await attendanceService.CreateManualSessionAsync(request, cancellationToken));

    [HttpPost("sessions/bulk")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<AttendanceSessionDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AttendanceSessionDetailDto>> CreateBulkSession(
        [FromBody] BulkAttendanceSessionRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await attendanceService.CreateBulkSessionAsync(request, cancellationToken));

    [HttpPut("sessions/{sessionId:guid}/records")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<AttendanceSessionDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceSessionDetailDto>> UpdateSessionRecords(
        Guid sessionId,
        [FromBody] UpdateAttendanceSessionRecordsRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.UpdateSessionRecordsAsync(sessionId, request, cancellationToken));

    [HttpPost("sessions/{sessionId:guid}/review")]
    [HasPermission(Permissions.Attendance.Approve)]
    [ProducesResponseType<AttendanceSessionDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceSessionDetailDto>> ReviewSession(
        Guid sessionId,
        [FromBody] ReviewAttendanceSessionRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.ReviewSessionAsync(sessionId, request, cancellationToken));

    [HttpPost("sessions/{sessionId:guid}/qr")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<QrAttendanceSessionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<QrAttendanceSessionDto>> GenerateQrCode(
        Guid sessionId,
        [FromBody] GenerateQrCodeRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.GenerateQrCodeAsync(sessionId, request, cancellationToken));

    [HttpPost("sessions/{sessionId:guid}/qr/close")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<AttendanceSessionDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceSessionDetailDto>> CloseQrCode(
        Guid sessionId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.CloseQrCodeAsync(sessionId, collegeId, cancellationToken));

    [HttpPost("qr/check-in")]
    [HasPermission(Permissions.Attendance.Self)]
    [ProducesResponseType<QrCheckInResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<QrCheckInResultDto>> CheckInWithQr(
        [FromBody] QrCheckInRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.CheckInWithQrAsync(request, cancellationToken));

    [HttpGet("biometric/devices")]
    [HasPermission(Permissions.Attendance.Read)]
    [ProducesResponseType<IReadOnlyList<BiometricDeviceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BiometricDeviceDto>>> GetBiometricDevices(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await biometricGateway.GetDevicesAsync(collegeId, cancellationToken));

    [HttpPost("biometric/devices")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<BiometricDeviceDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<BiometricDeviceDto>> RegisterBiometricDevice(
        [FromBody] CreateBiometricDeviceRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await biometricGateway.RegisterDeviceAsync(request, cancellationToken));

    [HttpPut("biometric/devices/{deviceId:guid}/status")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<BiometricDeviceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BiometricDeviceDto>> UpdateBiometricDeviceStatus(
        Guid deviceId,
        [FromBody] UpdateBiometricDeviceStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(await biometricGateway.UpdateDeviceStatusAsync(deviceId, request, cancellationToken));

    [HttpPost("biometric/ingest")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<BiometricIngestionResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BiometricIngestionResultDto>> IngestBiometricPunches(
        [FromBody] IngestBiometricPunchesRequest request,
        CancellationToken cancellationToken)
        => Ok(await biometricGateway.IngestPunchesAsync(request, cancellationToken));

    [HttpGet("biometric/logs")]
    [HasPermission(Permissions.Attendance.Read)]
    [ProducesResponseType<IReadOnlyList<BiometricPunchLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BiometricPunchLogDto>>> GetBiometricLogs(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? deviceId,
        CancellationToken cancellationToken)
        => Ok(await biometricGateway.GetPunchLogsAsync(collegeId, deviceId, cancellationToken));

    [HttpGet("corrections")]
    [HasPermission(Permissions.Attendance.Read)]
    [ProducesResponseType<IReadOnlyList<AttendanceCorrectionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AttendanceCorrectionDto>>> GetCorrections(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.GetCorrectionRequestsAsync(collegeId, studentId, cancellationToken));

    [HttpPost("corrections")]
    [HasPermission(Permissions.Attendance.Self)]
    [ProducesResponseType<AttendanceCorrectionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AttendanceCorrectionDto>> SubmitCorrection(
        [FromBody] SubmitAttendanceCorrectionRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await attendanceService.SubmitCorrectionRequestAsync(request, cancellationToken));

    [HttpPost("corrections/{correctionId:guid}/review")]
    [HasPermission(Permissions.Attendance.Approve)]
    [ProducesResponseType<AttendanceCorrectionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceCorrectionDto>> ReviewCorrection(
        Guid correctionId,
        [FromBody] ReviewAttendanceCorrectionRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.ReviewCorrectionRequestAsync(correctionId, request, cancellationToken));

    [HttpPost("shortage-alerts/evaluate")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<IReadOnlyList<AttendanceShortageAlertDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AttendanceShortageAlertDto>>> EvaluateShortageAlerts(
        [FromBody] EvaluateShortageAlertsRequest request,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.EvaluateShortageAlertsAsync(request, cancellationToken));

    [HttpPost("shortage-alerts/{alertId:guid}/acknowledge")]
    [HasPermission(Permissions.Attendance.Approve)]
    [ProducesResponseType<AttendanceShortageAlertDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceShortageAlertDto>> AcknowledgeShortageAlert(
        Guid alertId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.AcknowledgeShortageAlertAsync(alertId, collegeId, cancellationToken));

    [HttpPost("notify-parents")]
    [HasPermission(Permissions.Attendance.Mark)]
    [ProducesResponseType<object>(StatusCodes.Status200OK)]
    public async Task<ActionResult<object>> NotifyParents(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? sessionId,
        CancellationToken cancellationToken)
    {
        var count = await attendanceService.NotifyParentsForAbsencesAndShortagesAsync(collegeId, sessionId, cancellationToken);
        return Ok(new { notificationsDispatched = count });
    }

    [HttpGet("analytics")]
    [HasPermission(Permissions.Attendance.Read)]
    [ProducesResponseType<AttendanceAnalyticsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceAnalyticsDto>> GetAnalytics(
        [FromQuery] Guid? collegeId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] Guid? courseId,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.GetAnalyticsAsync(collegeId, fromDate, toDate, courseId, cancellationToken));

    [HttpGet("my-attendance")]
    [HasPermission(Permissions.Attendance.Self)]
    [ProducesResponseType<StudentPersonalAttendanceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentPersonalAttendanceDto>> GetMyAttendance(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await attendanceService.GetMyAttendanceAsync(collegeId, studentId, cancellationToken));

    [HttpGet("reports/export")]
    [HasPermission(Permissions.Attendance.Read)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] Guid? collegeId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] Guid? courseId,
        CancellationToken cancellationToken)
    {
        var file = await attendanceService.ExportAttendanceReportAsync(collegeId, fromDate, toDate, courseId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
