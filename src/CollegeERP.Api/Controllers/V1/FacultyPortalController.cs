using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Faculty.Abstractions;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/faculty-portal")]
[Produces("application/json", "application/problem+json")]
public sealed class FacultyPortalController(IFacultyPortalService portalService) : ControllerBase
{
    [HttpGet("dashboard")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<FacultyPortalDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyPortalDashboardDto>> GetDashboard(
        [FromQuery] Guid? facultyMemberId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetDashboardAsync(facultyMemberId, collegeId, cancellationToken));

    [HttpGet("subjects/{subjectId:guid}/students")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<IReadOnlyList<FacultyStudentListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyStudentListItemDto>>> GetSubjectStudents(
        Guid subjectId,
        [FromQuery] Guid? semesterId,
        [FromQuery] Guid? sectionId,
        [FromQuery] Guid? facultyMemberId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetSubjectStudentsAsync(subjectId, semesterId, sectionId, facultyMemberId, collegeId, cancellationToken));

    [HttpGet("attendance-sessions")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<IReadOnlyList<ClassAttendanceSessionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClassAttendanceSessionDto>>> GetAttendanceSessions(
        [FromQuery] Guid? facultyMemberId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetAttendanceSessionsAsync(facultyMemberId, collegeId, cancellationToken));

    [HttpPost("attendance-sessions")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<ClassAttendanceSessionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ClassAttendanceSessionDto>> SubmitClassAttendance(
        [FromBody] SubmitClassAttendanceRequest request,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.SubmitClassAttendanceAsync(request, facultyMemberId, cancellationToken));

    [HttpGet("assignments")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<IReadOnlyList<FacultyStudentAssignmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyStudentAssignmentDto>>> GetClassAssignments(
        [FromQuery] Guid? subjectId,
        [FromQuery] Guid? facultyMemberId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await portalService.GetClassAssignmentsAsync(subjectId, facultyMemberId, collegeId, cancellationToken));

    [HttpPost("assignments")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<IReadOnlyList<FacultyStudentAssignmentDto>>(StatusCodes.Status201Created)]
    public async Task<ActionResult<IReadOnlyList<FacultyStudentAssignmentDto>>> CreateClassAssignment(
        [FromBody] CreateClassAssignmentRequest request,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.CreateClassAssignmentAsync(request, facultyMemberId, cancellationToken));

    [HttpPut("assignments/{assignmentId:guid}/grade")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<FacultyStudentAssignmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyStudentAssignmentDto>> GradeAssignment(
        Guid assignmentId,
        [FromBody] GradeClassAssignmentBody body,
        CancellationToken cancellationToken)
        => Ok(await portalService.GradeStudentAssignmentAsync(assignmentId, body.Score, body.Feedback, body.CollegeId, cancellationToken));

    [HttpPost("marks-entry")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<IReadOnlyList<FacultyStudentListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyStudentListItemDto>>> BatchEnterMarks(
        [FromBody] BatchMarksEntryRequest request,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await portalService.BatchEnterMarksAsync(request, facultyMemberId, cancellationToken));

    [HttpPost("leaves")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<FacultyLeaveRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyLeaveRequestDto>> SubmitSelfLeaveRequest(
        [FromBody] CreateFacultyLeaveRequestCommand command,
        CancellationToken cancellationToken)
        => Created(string.Empty, await portalService.SubmitSelfLeaveRequestAsync(command, cancellationToken));

    [HttpPost("leaves/{leaveRequestId:guid}/cancel")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<FacultyLeaveRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyLeaveRequestDto>> CancelSelfLeaveRequest(
        Guid leaveRequestId,
        CancellationToken cancellationToken)
        => Ok(await portalService.CancelSelfLeaveRequestAsync(leaveRequestId, cancellationToken));

    [HttpPost("substitutions/{substitutionId:guid}/respond")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<FacultySubstitutionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultySubstitutionDto>> RespondSelfSubstitution(
        Guid substitutionId,
        [FromBody] RespondSubstitutionRequest request,
        CancellationToken cancellationToken)
        => Ok(await portalService.RespondSelfSubstitutionAsync(substitutionId, request, cancellationToken));

    [HttpPost("announcements/{announcementId:guid}/read")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAnnouncementRead(
        Guid announcementId,
        CancellationToken cancellationToken)
    {
        await portalService.MarkAnnouncementReadAsync(announcementId, cancellationToken);
        return NoContent();
    }

    [HttpPut("profile")]
    [HasPermission(Permissions.Faculty.Portal)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDetailDto>> UpdateSelfProfile(
        [FromBody] FacultySelfProfileUpdateRequest request,
        CancellationToken cancellationToken)
        => Ok(await portalService.UpdateSelfProfileAsync(request, cancellationToken));

    public sealed record GradeClassAssignmentBody(Guid? CollegeId, decimal Score, string? Feedback);
}
