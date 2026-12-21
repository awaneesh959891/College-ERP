using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Students.Abstractions;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/student-portal")]
[Produces("application/json", "application/problem+json")]
public sealed class StudentPortalController(IStudentPortalService portalService) : ControllerBase
{
    [HttpGet("dashboard")]
    [HasPermission(Permissions.Students.Portal)]
    [ProducesResponseType<StudentPortalDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentPortalDashboardDto>> GetDashboard(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetDashboardAsync(studentId, collegeId, cancellationToken));

    [HttpPost("requests")]
    [HasPermission(Permissions.Students.Portal)]
    [ProducesResponseType<StudentRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentRequestDto>> SubmitRequest(
        [FromBody] CreateStudentRequestCommand command,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.SubmitSelfRequestAsync(command, cancellationToken));

    [HttpPost("requests/{requestId:guid}/cancel")]
    [HasPermission(Permissions.Students.Portal)]
    [ProducesResponseType<StudentRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentRequestDto>> CancelRequest(
        Guid requestId,
        CancellationToken cancellationToken)
        => Ok(await portalService.CancelSelfRequestAsync(requestId, cancellationToken));

    [HttpPost("assignments/{assignmentId:guid}/submit")]
    [HasPermission(Permissions.Students.Portal)]
    [ProducesResponseType<StudentAssignmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentAssignmentDto>> SubmitAssignment(
        Guid assignmentId,
        [FromBody] SubmitAssignmentRequest request,
        CancellationToken cancellationToken)
        => Ok(await portalService.SubmitAssignmentAsync(assignmentId, request, cancellationToken));

    [HttpPost("notifications/{communicationId:guid}/read")]
    [HasPermission(Permissions.Students.Portal)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkNotificationRead(
        Guid communicationId,
        CancellationToken cancellationToken)
    {
        await portalService.MarkCommunicationReadAsync(communicationId, cancellationToken);
        return NoContent();
    }

    [HttpPut("profile")]
    [HasPermission(Permissions.Students.Portal)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> UpdateOwnProfile(
        [FromBody] UpdateSelfProfileRequest request,
        CancellationToken cancellationToken)
        => Ok(await portalService.UpdateSelfProfileAsync(request, cancellationToken));

    [HttpGet("documents/{documentId:guid}/download")]
    [HasPermission(Permissions.Students.Portal)]
    public async Task<IActionResult> DownloadOwnDocument(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var file = await portalService.DownloadOwnDocumentAsync(documentId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    // Staff / Faculty Portal Record Management Endpoints
    [HttpGet("timetable")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<IReadOnlyList<StudentTimetableEntryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentTimetableEntryDto>>> GetTimetable(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? sectionId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetTimetableEntriesAsync(collegeId, courseId, sectionId, cancellationToken));

    [HttpPost("timetable")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentTimetableEntryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentTimetableEntryDto>> CreateTimetableEntry(
        [FromBody] CreateTimetableEntryRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.CreateTimetableEntryAsync(request, cancellationToken));

    [HttpDelete("timetable/{entryId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteTimetableEntry(
        Guid entryId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await portalService.DeleteTimetableEntryAsync(entryId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("exams")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<IReadOnlyList<StudentExamScheduleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentExamScheduleDto>>> GetExamSchedules(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? courseId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetExamSchedulesAsync(collegeId, courseId, cancellationToken));

    [HttpPost("exams")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentExamScheduleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentExamScheduleDto>> CreateExamSchedule(
        [FromBody] CreateExamScheduleRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.CreateExamScheduleAsync(request, cancellationToken));

    [HttpDelete("exams/{examId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteExamSchedule(
        Guid examId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await portalService.DeleteExamScheduleAsync(examId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("students/{studentId:guid}/assignments")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentAssignmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentAssignmentDto>> CreateAssignment(
        Guid studentId,
        [FromBody] CreateAssignmentRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.CreateAssignmentAsync(studentId, request, cancellationToken));

    [HttpPut("assignments/{assignmentId:guid}/grade")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentAssignmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentAssignmentDto>> GradeAssignment(
        Guid assignmentId,
        [FromBody] GradeAssignmentRequest request,
        CancellationToken cancellationToken)
        => Ok(await portalService.GradeAssignmentAsync(assignmentId, request, cancellationToken));

    [HttpGet("students/{studentId:guid}/fees")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<StudentFeeSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentFeeSummaryDto>> GetStudentFees(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetStudentFeesAsync(studentId, collegeId, cancellationToken));

    [HttpPost("students/{studentId:guid}/fees")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentFeeItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentFeeItemDto>> CreateFeeItem(
        Guid studentId,
        [FromBody] CreateFeeItemRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.CreateFeeItemAsync(studentId, request, cancellationToken));

    [HttpPost("students/{studentId:guid}/fee-payments")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentFeePaymentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentFeePaymentDto>> RecordFeePayment(
        Guid studentId,
        [FromBody] RecordFeePaymentRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.RecordFeePaymentAsync(studentId, request, cancellationToken));

    [HttpGet("students/{studentId:guid}/library-loans")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<IReadOnlyList<StudentLibraryLoanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentLibraryLoanDto>>> GetLibraryLoans(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetStudentLibraryLoansAsync(studentId, collegeId, cancellationToken));

    [HttpPost("students/{studentId:guid}/library-loans")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentLibraryLoanDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentLibraryLoanDto>> CreateLibraryLoan(
        Guid studentId,
        [FromBody] CreateLibraryLoanRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.CreateLibraryLoanAsync(studentId, request, cancellationToken));

    [HttpPost("library-loans/{loanId:guid}/return")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentLibraryLoanDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentLibraryLoanDto>> ReturnLibraryLoan(
        Guid loanId,
        [FromBody] ReturnLibraryLoanRequest request,
        CancellationToken cancellationToken)
        => Ok(await portalService.ReturnLibraryLoanAsync(loanId, request, cancellationToken));
}
