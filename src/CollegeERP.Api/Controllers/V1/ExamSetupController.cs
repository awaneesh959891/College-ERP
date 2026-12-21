using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Exams.Abstractions;
using CollegeERP.Application.Exams.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/exams")]
[Produces("application/json", "application/problem+json")]
public sealed class ExamSetupController(IExamSetupService setupService) : ControllerBase
{
    [HttpGet("grading-systems")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<GradingSystemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GradingSystemDto>>> GetGradingSystems(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetGradingSystemsAsync(collegeId, cancellationToken));

    [HttpPost("grading-systems")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<GradingSystemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GradingSystemDto>> UpsertGradingSystem(
        [FromBody] UpsertGradingSystemRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpsertGradingSystemAsync(request, cancellationToken));

    [HttpGet("types")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<ExamTypeConfigDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamTypeConfigDto>>> GetExamTypes(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetExamTypesAsync(collegeId, cancellationToken));

    [HttpPost("types")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<ExamTypeConfigDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExamTypeConfigDto>> CreateExamType(
        [FromBody] UpsertExamTypeRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateExamTypeAsync(request, cancellationToken));

    [HttpGet("cycles")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<PagedResponse<ExamCycleListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ExamCycleListItemDto>>> GetExamCycles(
        [FromQuery] ExamCycleFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetExamCyclesAsync(request, cancellationToken));

    [HttpGet("cycles/{examCycleId:guid}")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<ExamCycleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamCycleDetailDto>> GetExamCycleDetail(
        Guid examCycleId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetExamCycleDetailAsync(examCycleId, collegeId, cancellationToken));

    [HttpPost("cycles")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<ExamCycleDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExamCycleDetailDto>> CreateExamCycle(
        [FromBody] CreateExamCycleRequest request,
        CancellationToken cancellationToken)
    {
        var created = await setupService.CreateExamCycleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetExamCycleDetail), new { examCycleId = created.Cycle.Id }, created);
    }

    [HttpPost("cycles/{examCycleId:guid}/slots")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<ExamScheduleSlotDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExamScheduleSlotDto>> CreateSlot(
        Guid examCycleId,
        [FromBody] CreateExamSlotRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateScheduleSlotAsync(examCycleId, request, cancellationToken));

    [HttpPost("cycles/{examCycleId:guid}/halls")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<ExamHallAllocationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExamHallAllocationDto>> AllocateHall(
        Guid examCycleId,
        [FromBody] AllocateExamHallRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.AllocateHallAndInvigilatorsAsync(examCycleId, request, cancellationToken));

    [HttpPost("cycles/{examCycleId:guid}/seating")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<IReadOnlyList<ExamSeatAssignmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamSeatAssignmentDto>>> GenerateSeating(
        Guid examCycleId,
        [FromBody] AutoGenerateSeatingRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.AutoGenerateSeatingAsync(examCycleId, request, cancellationToken));

    [HttpPost("cycles/{examCycleId:guid}/hall-tickets")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<IReadOnlyList<ExamHallTicketDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamHallTicketDto>>> GenerateHallTickets(
        Guid examCycleId,
        [FromBody] GenerateHallTicketsRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.GenerateHallTicketsAsync(examCycleId, request, cancellationToken));

    [HttpPost("cycles/{examCycleId:guid}/hall-tickets/{ticketId:guid}/revoke")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<ExamHallTicketDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamHallTicketDto>> RevokeHallTicket(
        Guid examCycleId,
        Guid ticketId,
        [FromBody] RevokeHallTicketRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.RevokeHallTicketAsync(examCycleId, ticketId, request, cancellationToken));

    [HttpPost("cycles/{examCycleId:guid}/hall-tickets/{ticketId:guid}/reissue")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<ExamHallTicketDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ExamHallTicketDto>> ReissueHallTicket(
        Guid examCycleId,
        Guid ticketId,
        [FromBody] ReissueHallTicketRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.ReissueHallTicketAsync(examCycleId, ticketId, request, cancellationToken));

    [HttpGet("my-hall-tickets")]
    [HasPermission(Permissions.Exams.Self)]
    [ProducesResponseType<IReadOnlyList<ExamHallTicketDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExamHallTicketDto>>> GetMyHallTickets(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetMyHallTicketsAsync(collegeId, studentId, cancellationToken));

    [AllowAnonymous]
    [HttpGet("hall-tickets/verify/{ticketNumber}")]
    [ProducesResponseType<PublicHallTicketVerificationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicHallTicketVerificationDto>> VerifyHallTicketPublic(
        string ticketNumber,
        CancellationToken cancellationToken)
        => Ok(await setupService.VerifyHallTicketPublicAsync(ticketNumber, cancellationToken));

    [HttpGet("question-bank")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<QuestionBankItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestionBankItemDto>>> GetQuestionBank(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? subjectId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetQuestionBankAsync(collegeId, subjectId, cancellationToken));

    [HttpPost("question-bank")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<QuestionBankItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<QuestionBankItemDto>> CreateQuestionBankItem(
        [FromBody] CreateQuestionBankItemRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateQuestionBankItemAsync(request, cancellationToken));

    [HttpGet("question-papers")]
    [HasPermission(Permissions.Exams.Read)]
    [ProducesResponseType<IReadOnlyList<QuestionPaperDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuestionPaperDto>>> GetQuestionPapers(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? subjectId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetQuestionPapersAsync(collegeId, subjectId, cancellationToken));

    [HttpPost("question-papers")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<QuestionPaperDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<QuestionPaperDto>> CreateQuestionPaper(
        [FromBody] CreateQuestionPaperRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.CreateQuestionPaperAsync(request, cancellationToken));

    [HttpPost("question-papers/{paperId:guid}/{actionName}")]
    [HasPermission(Permissions.Exams.Manage)]
    [ProducesResponseType<QuestionPaperDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<QuestionPaperDto>> AdvanceQuestionPaperStatus(
        Guid paperId,
        string actionName,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.AdvanceQuestionPaperStatusAsync(paperId, collegeId, actionName, cancellationToken));
}
