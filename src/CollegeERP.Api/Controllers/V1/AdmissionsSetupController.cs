using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Admissions.Abstractions;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/admissions")]
[Produces("application/json", "application/problem+json")]
public sealed class AdmissionsSetupController(IAdmissionSetupService setupService) : ControllerBase
{
    [HttpGet("cycles")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<AdmissionCycleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdmissionCycleDto>>> GetCycles(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetCyclesAsync(collegeId, cancellationToken));

    [HttpPost("cycles")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<AdmissionCycleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdmissionCycleDto>> CreateCycle(
        [FromBody] UpsertAdmissionCycleRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateCycleAsync(request, cancellationToken));

    [HttpPut("cycles/{id:guid}")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<AdmissionCycleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionCycleDto>> UpdateCycle(
        Guid id,
        [FromBody] UpsertAdmissionCycleRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpdateCycleAsync(id, request, cancellationToken));

    [HttpDelete("cycles/{id:guid}")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCycle(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await setupService.DeleteCycleAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("form-configs")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<AdmissionFormConfigDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdmissionFormConfigDto>>> GetFormConfigs(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? admissionCycleId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetFormConfigsAsync(collegeId, admissionCycleId, cancellationToken));

    [HttpPut("form-configs")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<AdmissionFormConfigDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionFormConfigDto>> UpsertFormConfig(
        [FromBody] UpsertAdmissionFormConfigRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpsertFormConfigAsync(request, cancellationToken));

    [HttpGet("quota-rules")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<AdmissionQuotaRuleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdmissionQuotaRuleDto>>> GetQuotaRules(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? admissionCycleId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetQuotaRulesAsync(collegeId, admissionCycleId, cancellationToken));

    [HttpPost("quota-rules")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<AdmissionQuotaRuleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdmissionQuotaRuleDto>> CreateQuotaRule(
        [FromBody] UpsertAdmissionQuotaRuleRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateQuotaRuleAsync(request, cancellationToken));

    [HttpPut("quota-rules/{id:guid}")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<AdmissionQuotaRuleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionQuotaRuleDto>> UpdateQuotaRule(
        Guid id,
        [FromBody] UpsertAdmissionQuotaRuleRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpdateQuotaRuleAsync(id, request, cancellationToken));

    [HttpDelete("quota-rules/{id:guid}")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteQuotaRule(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await setupService.DeleteQuotaRuleAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("entrance-exams")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<EntranceExamDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntranceExamDto>>> GetEntranceExams(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? admissionCycleId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetEntranceExamsAsync(collegeId, admissionCycleId, cancellationToken));

    [HttpPost("entrance-exams")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<EntranceExamDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EntranceExamDto>> CreateEntranceExam(
        [FromBody] UpsertEntranceExamRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateEntranceExamAsync(request, cancellationToken));

    [HttpPut("entrance-exams/{id:guid}")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<EntranceExamDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EntranceExamDto>> UpdateEntranceExam(
        Guid id,
        [FromBody] UpsertEntranceExamRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpdateEntranceExamAsync(id, request, cancellationToken));

    [HttpGet("entrance-exams/{examId:guid}/scores")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<EntranceExamScoreDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntranceExamScoreDto>>> GetExamScores(
        Guid examId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetExamScoresAsync(examId, collegeId, cancellationToken));

    [HttpPost("entrance-exams/{examId:guid}/scores")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<EntranceExamScoreDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EntranceExamScoreDto>> RecordExamScore(
        Guid examId,
        [FromBody] RecordEntranceExamScoreRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.RecordExamScoreAsync(examId, request, cancellationToken));

    [HttpGet("counseling-sessions")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<CounselingSessionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CounselingSessionDto>>> GetCounselingSessions(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? admissionCycleId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetCounselingSessionsAsync(collegeId, admissionCycleId, cancellationToken));

    [HttpPost("counseling-sessions")]
    [HasPermission(Permissions.Admissions.Manage)]
    [ProducesResponseType<CounselingSessionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CounselingSessionDto>> CreateCounselingSession(
        [FromBody] UpsertCounselingSessionRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateCounselingSessionAsync(request, cancellationToken));

    [HttpGet("counseling-sessions/{sessionId:guid}/appointments")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<CounselingAppointmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CounselingAppointmentDto>>> GetAppointments(
        Guid sessionId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetAppointmentsAsync(sessionId, collegeId, cancellationToken));

    [HttpPost("counseling-sessions/{sessionId:guid}/appointments")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<CounselingAppointmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CounselingAppointmentDto>> ScheduleAppointment(
        Guid sessionId,
        [FromBody] ScheduleCounselingAppointmentRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.ScheduleAppointmentAsync(sessionId, request, cancellationToken));

    [HttpPut("counseling-appointments/{appointmentId:guid}/attendance")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<CounselingAppointmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CounselingAppointmentDto>> MarkAttendance(
        Guid appointmentId,
        [FromBody] MarkCounselingAttendanceRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.MarkAttendanceAsync(appointmentId, request, cancellationToken));
}
