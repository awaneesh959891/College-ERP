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
[Route("api/v{version:apiVersion}/timetables")]
[Produces("application/json", "application/problem+json")]
public sealed class TimetableController(ITimetableService timetableService) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Timetable.Read)]
    [ProducesResponseType<PagedResponse<TimetableScheduleListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<TimetableScheduleListItemDto>>> GetSchedules(
        [FromQuery] TimetableScheduleFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await timetableService.GetSchedulesAsync(request, cancellationToken));

    [HttpGet("{scheduleId:guid}")]
    [HasPermission(Permissions.Timetable.Read)]
    [ProducesResponseType<TimetableScheduleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TimetableScheduleDetailDto>> GetScheduleDetail(
        Guid scheduleId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await timetableService.GetScheduleDetailAsync(scheduleId, collegeId, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType<TimetableScheduleDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TimetableScheduleDetailDto>> CreateSchedule(
        [FromBody] CreateTimetableScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var created = await timetableService.CreateScheduleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetScheduleDetail), new { scheduleId = created.Id }, created);
    }

    [HttpPut("{scheduleId:guid}")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType<TimetableScheduleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TimetableScheduleDetailDto>> UpdateSchedule(
        Guid scheduleId,
        [FromBody] UpdateTimetableScheduleRequest request,
        CancellationToken cancellationToken)
        => Ok(await timetableService.UpdateScheduleAsync(scheduleId, request, cancellationToken));

    [HttpPost("check-conflicts")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType<IReadOnlyList<TimetableConflictDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TimetableConflictDto>>> CheckConflicts(
        [FromBody] CheckTimetableConflictsRequest request,
        CancellationToken cancellationToken)
        => Ok(await timetableService.CheckConflictsAsync(request, cancellationToken));

    [HttpPost("{scheduleId:guid}/entries")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType<TimetableEntryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TimetableEntryDto>> AddEntry(
        Guid scheduleId,
        [FromBody] UpsertTimetableEntryRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await timetableService.AddEntryAsync(scheduleId, request, cancellationToken));

    [HttpPut("entries/{entryId:guid}")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType<TimetableEntryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TimetableEntryDto>> UpdateEntry(
        Guid entryId,
        [FromBody] UpsertTimetableEntryRequest request,
        CancellationToken cancellationToken)
        => Ok(await timetableService.UpdateEntryAsync(entryId, request, cancellationToken));

    [HttpDelete("entries/{entryId:guid}")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteEntry(
        Guid entryId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await timetableService.DeleteEntryAsync(entryId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{scheduleId:guid}/publish")]
    [HasPermission(Permissions.Timetable.Publish)]
    [ProducesResponseType<TimetableScheduleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TimetableScheduleDetailDto>> PublishSchedule(
        Guid scheduleId,
        [FromBody] PublishTimetableRequest request,
        CancellationToken cancellationToken)
        => Ok(await timetableService.PublishScheduleAsync(scheduleId, request, cancellationToken));

    [HttpPost("{scheduleId:guid}/new-version")]
    [HasPermission(Permissions.Timetable.Publish)]
    [ProducesResponseType<TimetableScheduleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TimetableScheduleDetailDto>> CreateNewVersion(
        Guid scheduleId,
        [FromBody] CreateNewTimetableVersionRequest request,
        CancellationToken cancellationToken)
        => Ok(await timetableService.CreateNewDraftVersionAsync(scheduleId, request, cancellationToken));

    [HttpPost("{scheduleId:guid}/archive")]
    [HasPermission(Permissions.Timetable.Publish)]
    [ProducesResponseType<TimetableScheduleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TimetableScheduleDetailDto>> ArchiveSchedule(
        Guid scheduleId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await timetableService.ArchiveScheduleAsync(scheduleId, collegeId, cancellationToken));

    [HttpGet("faculty-availability")]
    [HasPermission(Permissions.Timetable.Read)]
    [ProducesResponseType<IReadOnlyList<FacultyAvailabilitySlotDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacultyAvailabilitySlotDto>>> GetFacultyAvailability(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await timetableService.GetFacultyAvailabilityAsync(collegeId, facultyMemberId, cancellationToken));

    [HttpPost("faculty-availability")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType<FacultyAvailabilitySlotDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyAvailabilitySlotDto>> UpsertFacultyAvailability(
        [FromBody] UpsertFacultyAvailabilityRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await timetableService.UpsertFacultyAvailabilityAsync(request, cancellationToken));

    [HttpDelete("faculty-availability/{availabilityId:guid}")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteFacultyAvailability(
        Guid availabilityId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await timetableService.DeleteFacultyAvailabilityAsync(availabilityId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("substitutions")]
    [HasPermission(Permissions.Timetable.Manage)]
    [ProducesResponseType<TimetableSubstitutionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TimetableSubstitutionDto>> CreateSubstitution(
        [FromBody] CreateTimetableSubstitutionRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await timetableService.CreateSubstitutionAsync(request, cancellationToken));

    [HttpGet("room-availability")]
    [HasPermission(Permissions.Timetable.Read)]
    [ProducesResponseType<IReadOnlyList<RoomAvailabilityDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoomAvailabilityDto>>> GetRoomAvailability(
        [FromQuery] Guid? collegeId,
        [FromQuery] DayOfWeek dayOfWeek,
        [FromQuery] TimeOnly startTime,
        [FromQuery] TimeOnly endTime,
        CancellationToken cancellationToken)
        => Ok(await timetableService.GetRoomAvailabilityAsync(collegeId, dayOfWeek, startTime, endTime, cancellationToken));

    [HttpGet("student-view")]
    [HasPermission(Permissions.Timetable.Read)]
    [ProducesResponseType<ResolvedTimetableViewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ResolvedTimetableViewDto>> GetStudentView(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await timetableService.GetStudentTimetableViewAsync(collegeId, studentId, cancellationToken));

    [HttpGet("faculty-view")]
    [HasPermission(Permissions.Timetable.Read)]
    [ProducesResponseType<ResolvedTimetableViewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ResolvedTimetableViewDto>> GetFacultyView(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? facultyMemberId,
        CancellationToken cancellationToken)
        => Ok(await timetableService.GetFacultyTimetableViewAsync(collegeId, facultyMemberId, cancellationToken));
}
