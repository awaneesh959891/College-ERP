using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Reporting.Abstractions;
using CollegeERP.Application.Reporting.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/reporting")]
[Produces("application/json", "application/problem+json")]
public sealed class ReportingController(IReportingService reportingService) : ControllerBase
{
    [HttpGet("dashboard")]
    [HasPermission(Permissions.Reporting.Read)]
    [ProducesResponseType<RoleDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDashboardDto>> GetDashboard(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.GetRoleDashboardAsync(collegeId, cancellationToken));

    [HttpPost("query")]
    [HasPermission(Permissions.Reporting.Read)]
    [ProducesResponseType<ReportDataResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportDataResultDto>> QueryReport(
        [FromBody] ReportFilterRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.QueryReportAsync(request, cancellationToken));

    [HttpGet("runs")]
    [HasPermission(Permissions.Reporting.Read)]
    [ProducesResponseType<IReadOnlyList<ReportExecutionRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReportExecutionRecordDto>>> GetHistory(
        [FromQuery] Guid? collegeId,
        [FromQuery] ReportCategory? category,
        [FromQuery] int take = 100,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.GetReportHistoryAsync(collegeId, category, take, cancellationToken));

    [HttpPost("runs")]
    [HasPermission(Permissions.Reporting.Export)]
    [ProducesResponseType<ReportExecutionRecordDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ReportExecutionRecordDto>> GenerateReport(
        [FromBody] GenerateReportRunRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await reportingService.CreateAndRunReportAsync(request, cancellationToken));

    [HttpGet("runs/{runId:guid}/download")]
    [HasPermission(Permissions.Reporting.Export)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> DownloadReport(
        Guid runId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers.UserAgent.ToString();
        var file = await reportingService.DownloadReportAsync(runId, collegeId, ip, ua, cancellationToken);
        return File(file.ContentBytes, file.ContentType, file.FileName);
    }

    [HttpGet("downloads")]
    [HasPermission(Permissions.Reporting.Read)]
    [ProducesResponseType<IReadOnlyList<ReportDownloadLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReportDownloadLogDto>>> GetDownloadLogs(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? runId,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.GetDownloadLogsAsync(collegeId, runId, cancellationToken));

    [HttpPost("process-queue")]
    [HasPermission(Permissions.Reporting.Schedule)]
    [ProducesResponseType<ReportQueueProcessSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportQueueProcessSummaryDto>> ProcessQueue(
        [FromQuery] Guid? collegeId,
        [FromQuery] int batchSize = 50,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.ProcessPendingReportQueueAsync(collegeId, batchSize, cancellationToken));

    [HttpGet("schedules")]
    [HasPermission(Permissions.Reporting.Read)]
    [ProducesResponseType<IReadOnlyList<ScheduledReportDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ScheduledReportDto>>> GetSchedules(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.GetScheduledReportsAsync(collegeId, cancellationToken));

    [HttpPost("schedules")]
    [HasPermission(Permissions.Reporting.Schedule)]
    [ProducesResponseType<ScheduledReportDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ScheduledReportDto>> UpsertSchedule(
        [FromBody] UpsertScheduledReportRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await reportingService.UpsertScheduledReportAsync(request, cancellationToken));

    [HttpPost("schedules/{scheduleId:guid}/toggle")]
    [HasPermission(Permissions.Reporting.Schedule)]
    [ProducesResponseType<ScheduledReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ScheduledReportDto>> ToggleSchedule(
        Guid scheduleId,
        [FromQuery] Guid? collegeId,
        [FromQuery] bool isActive,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.ToggleScheduledReportAsync(scheduleId, collegeId, isActive, cancellationToken));

    [HttpPost("schedules/{scheduleId:guid}/run")]
    [HasPermission(Permissions.Reporting.Schedule)]
    [ProducesResponseType<ReportExecutionRecordDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportExecutionRecordDto>> RunScheduleNow(
        Guid scheduleId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await reportingService.RunScheduledReportNowAsync(scheduleId, collegeId, cancellationToken));
}
