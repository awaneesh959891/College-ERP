using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Exams.Abstractions;
using CollegeERP.Application.Exams.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/exam-results")]
[Produces("application/json", "application/problem+json")]
public sealed class ExamResultsController(IExamResultsService resultsService) : ControllerBase
{
    [HttpGet("slots/{examScheduleSlotId:guid}/marks")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<MarksGridRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MarksGridRowDto>>> GetMarksGrid(
        Guid examScheduleSlotId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetMarksGridAsync(examScheduleSlotId, collegeId, cancellationToken));

    [HttpPost("marks")]
    [HasPermission(Permissions.Exams.Marks)]
    [ProducesResponseType<IReadOnlyList<MarksGridRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MarksGridRowDto>>> BatchEnterMarks(
        [FromBody] BatchEnterExamMarksRequest request,
        CancellationToken cancellationToken)
        => Ok(await resultsService.BatchEnterMarksAsync(request, cancellationToken));

    [HttpPost("marks/verify")]
    [HasPermission(Permissions.Exams.Approve)]
    [ProducesResponseType<IReadOnlyList<MarksGridRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MarksGridRowDto>>> VerifyMarks(
        [FromBody] VerifyOrApproveMarksRequest request,
        CancellationToken cancellationToken)
        => Ok(await resultsService.VerifyMarksAsync(request, cancellationToken));

    [HttpPost("marks/approve")]
    [HasPermission(Permissions.Exams.Approve)]
    [ProducesResponseType<IReadOnlyList<MarksGridRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MarksGridRowDto>>> ApproveMarks(
        [FromBody] VerifyOrApproveMarksRequest request,
        CancellationToken cancellationToken)
        => Ok(await resultsService.ApproveMarksAsync(request, cancellationToken));

    [HttpPost("cycles/{examCycleId:guid}/publish")]
    [HasPermission(Permissions.Exams.Approve)]
    [ProducesResponseType<ExamResultVersionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamResultVersionDto>> PublishResults(
        Guid examCycleId,
        [FromBody] PublishExamResultsRequest request,
        CancellationToken cancellationToken)
        => Ok(await resultsService.PublishCycleResultsAsync(examCycleId, request, cancellationToken));

    [HttpGet("cycles/{examCycleId:guid}/results")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<StudentSemesterResultDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentSemesterResultDto>>> GetCycleResults(
        Guid examCycleId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetCycleResultsAsync(examCycleId, collegeId, cancellationToken));

    [HttpGet("cycles/{examCycleId:guid}/versions")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<ExamResultVersionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamResultVersionDto>>> GetResultVersions(
        Guid examCycleId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetResultVersionsAsync(examCycleId, collegeId, cancellationToken));

    [HttpGet("cycles/{examCycleId:guid}/audit-logs")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<ExamResultAuditLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamResultAuditLogDto>>> GetResultAuditLogs(
        Guid examCycleId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetResultAuditLogsAsync(examCycleId, collegeId, cancellationToken));

    [HttpGet("revaluations")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<RevaluationRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RevaluationRequestDto>>> GetRevaluations(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? examCycleId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetRevaluationRequestsAsync(collegeId, examCycleId, cancellationToken));

    [HttpPost("revaluations")]
    [HasPermission(Permissions.Exams.Self)]
    [ProducesResponseType<RevaluationRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RevaluationRequestDto>> SubmitRevaluation(
        [FromBody] SubmitRevaluationRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await resultsService.SubmitRevaluationAsync(request, cancellationToken));

    [HttpPost("revaluations/{revaluationId:guid}/review")]
    [HasPermission(Permissions.Exams.Approve)]
    [ProducesResponseType<RevaluationRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RevaluationRequestDto>> ReviewRevaluation(
        Guid revaluationId,
        [FromBody] ReviewRevaluationRequest request,
        CancellationToken cancellationToken)
        => Ok(await resultsService.ReviewRevaluationAsync(revaluationId, request, cancellationToken));

    [HttpGet("backlogs")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<StudentBacklogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentBacklogDto>>> GetBacklogs(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetBacklogsAsync(collegeId, studentId, cancellationToken));

    [HttpPost("backlogs/{backlogId:guid}/supplementary")]
    [HasPermission(Permissions.Exams.Marks)]
    [ProducesResponseType<StudentBacklogDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentBacklogDto>> RegisterSupplementary(
        Guid backlogId,
        [FromBody] RegisterSupplementaryExamRequest request,
        CancellationToken cancellationToken)
        => Ok(await resultsService.RegisterSupplementaryAsync(backlogId, request, cancellationToken));

    [HttpGet("transcript")]
    [HasPermission(Permissions.Exams.Self)]
    [ProducesResponseType<StudentTranscriptDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentTranscriptDto>> GetStudentTranscript(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetStudentTranscriptAsync(collegeId, studentId, cancellationToken));

    [HttpGet("analytics")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<ExamAnalyticsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamAnalyticsDto>> GetAnalytics(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? examCycleId,
        CancellationToken cancellationToken)
        => Ok(await resultsService.GetAnalyticsAsync(collegeId, examCycleId, cancellationToken));

    [HttpGet("analytics/export")]
    [HasPermission(Permissions.Exams.Read)]
    public async Task<IActionResult> ExportAnalytics(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? examCycleId,
        CancellationToken cancellationToken)
    {
        var file = await resultsService.ExportAnalyticsAsync(collegeId, examCycleId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
