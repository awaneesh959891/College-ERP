using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Faculty.Abstractions;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/faculty")]
[Produces("application/json", "application/problem+json")]
public sealed class FacultyOperationsController(IFacultyOperationsService operationsService) : ControllerBase
{
    [HttpGet("subject-allocations")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultySubjectAllocationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultySubjectAllocationDto>>> GetSubjectAllocations(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetSubjectAllocationsAsync(collegeId, facultyMemberId, cancellationToken));

    [HttpPost("{facultyMemberId:guid}/subject-allocations")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultySubjectAllocationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultySubjectAllocationDto>> CreateSubjectAllocation(
        Guid facultyMemberId,
        [FromBody] CreateFacultySubjectAllocationRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateSubjectAllocationAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("subject-allocations/{allocationId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSubjectAllocation(
        Guid allocationId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await operationsService.DeleteSubjectAllocationAsync(allocationId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("class-allocations")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultyClassAllocationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyClassAllocationDto>>> GetClassAllocations(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetClassAllocationsAsync(collegeId, facultyMemberId, cancellationToken));

    [HttpPost("{facultyMemberId:guid}/class-allocations")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyClassAllocationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyClassAllocationDto>> CreateClassAllocation(
        Guid facultyMemberId,
        [FromBody] CreateFacultyClassAllocationRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateClassAllocationAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("class-allocations/{allocationId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteClassAllocation(
        Guid allocationId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await operationsService.DeleteClassAllocationAsync(allocationId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("timetable")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultyTimetableSlotDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyTimetableSlotDto>>> GetTimetableSlots(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetTimetableSlotsAsync(collegeId, facultyMemberId, cancellationToken));

    [HttpPost("{facultyMemberId:guid}/timetable")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyTimetableSlotDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyTimetableSlotDto>> CreateTimetableSlot(
        Guid facultyMemberId,
        [FromBody] CreateFacultyTimetableSlotRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateTimetableSlotAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("timetable/{slotId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteTimetableSlot(
        Guid slotId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await operationsService.DeleteTimetableSlotAsync(slotId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("workload")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultyWorkloadSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyWorkloadSummaryDto>>> GetWorkloadSummary(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetWorkloadSummaryAsync(collegeId, cancellationToken));

    [HttpGet("attendance")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<PagedResponse<FacultyAttendanceRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<FacultyAttendanceRecordDto>>> GetAttendance(
        [FromQuery] FacultyAttendanceFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetAttendanceAsync(request, cancellationToken));

    [HttpPost("attendance")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyAttendanceRecordDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyAttendanceRecordDto>> UpsertAttendance(
        [FromBody] UpsertFacultyAttendanceRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.UpsertAttendanceAsync(request, cancellationToken));

    [HttpGet("leaves")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<PagedResponse<FacultyLeaveRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<FacultyLeaveRequestDto>>> GetLeaveRequests(
        [FromQuery] FacultyLeaveFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetLeaveRequestsAsync(request, cancellationToken));

    [HttpPost("{facultyMemberId:guid}/leaves")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyLeaveRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyLeaveRequestDto>> CreateLeaveRequest(
        Guid facultyMemberId,
        [FromBody] CreateFacultyLeaveRequestCommand command,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateLeaveRequestAsync(facultyMemberId, command, cancellationToken));

    [HttpPost("leaves/{leaveRequestId:guid}/review")]
    [HasPermission(Permissions.Faculty.Approvals)]
    [ProducesResponseType<FacultyLeaveRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyLeaveRequestDto>> ReviewLeaveRequest(
        Guid leaveRequestId,
        [FromBody] ReviewFacultyLeaveRequestCommand command,
        CancellationToken cancellationToken)
        => Ok(await operationsService.ReviewLeaveRequestAsync(leaveRequestId, command, cancellationToken));

    [HttpGet("substitutions")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultySubstitutionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultySubstitutionDto>>> GetSubstitutions(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetSubstitutionsAsync(collegeId, facultyMemberId, cancellationToken));

    [HttpPost("substitutions")]
    [HasPermission(Permissions.Faculty.Approvals)]
    [ProducesResponseType<FacultySubstitutionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultySubstitutionDto>> CreateSubstitution(
        [FromBody] CreateFacultySubstitutionRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateSubstitutionAsync(request, cancellationToken));

    [HttpPost("substitutions/{substitutionId:guid}/respond")]
    [HasPermission(Permissions.Faculty.Approvals)]
    [ProducesResponseType<FacultySubstitutionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultySubstitutionDto>> RespondSubstitution(
        Guid substitutionId,
        [FromBody] RespondSubstitutionRequest request,
        CancellationToken cancellationToken)
        => Ok(await operationsService.RespondSubstitutionAsync(substitutionId, request, cancellationToken));

    [HttpGet("exam-responsibilities")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultyExamResponsibilityDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyExamResponsibilityDto>>> GetExamResponsibilities(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetExamResponsibilitiesAsync(collegeId, facultyMemberId, cancellationToken));

    [HttpPost("{facultyMemberId:guid}/exam-responsibilities")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyExamResponsibilityDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyExamResponsibilityDto>> CreateExamResponsibility(
        Guid facultyMemberId,
        [FromBody] CreateFacultyExamResponsibilityRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateExamResponsibilityAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("exam-responsibilities/{examDutyId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteExamResponsibility(
        Guid examDutyId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await operationsService.DeleteExamResponsibilityAsync(examDutyId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("announcements")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultyAnnouncementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyAnnouncementDto>>> GetAnnouncements(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? departmentId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetAnnouncementsAsync(collegeId, departmentId, cancellationToken));

    [HttpPost("announcements")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyAnnouncementDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyAnnouncementDto>> CreateAnnouncement(
        [FromBody] CreateFacultyAnnouncementRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreateAnnouncementAsync(request, cancellationToken));

    [HttpDelete("announcements/{announcementId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAnnouncement(
        Guid announcementId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await operationsService.DeleteAnnouncementAsync(announcementId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("performance")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<IReadOnlyList<FacultyPerformanceRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyPerformanceRecordDto>>> GetPerformanceRecords(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await operationsService.GetPerformanceRecordsAsync(collegeId, facultyMemberId, cancellationToken));

    [HttpPost("{facultyMemberId:guid}/performance")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyPerformanceRecordDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyPerformanceRecordDto>> CreatePerformanceRecord(
        Guid facultyMemberId,
        [FromBody] CreateFacultyPerformanceRecordRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await operationsService.CreatePerformanceRecordAsync(facultyMemberId, request, cancellationToken));
}
