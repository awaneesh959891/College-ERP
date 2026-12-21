using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Administration.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/admin")]
[Produces("application/json", "application/problem+json")]
public sealed class FacilitiesAndCalendarController(IFacilitiesAndCalendarService service) : ControllerBase
{
    [HttpGet("buildings")]
    [HasPermission(Permissions.Administration.FacilitiesRead)]
    [ProducesResponseType<PagedResponse<BuildingDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<BuildingDto>>> GetBuildings(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetBuildingsAsync(request, cancellationToken));

    [HttpPost("buildings")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [ProducesResponseType<BuildingDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<BuildingDto>> CreateBuilding(
        [FromBody] UpsertBuildingRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateBuildingAsync(request, cancellationToken));

    [HttpPut("buildings/{id:guid}")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [ProducesResponseType<BuildingDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BuildingDto>> UpdateBuilding(
        Guid id,
        [FromBody] UpsertBuildingRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateBuildingAsync(id, request, cancellationToken));

    [HttpDelete("buildings/{id:guid}")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteBuilding(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteBuildingAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("buildings/import")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportBuildings(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await service.ImportBuildingsAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("buildings/export")]
    [HasPermission(Permissions.Administration.FacilitiesRead)]
    public async Task<IActionResult> ExportBuildings(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportBuildingsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("classrooms")]
    [HasPermission(Permissions.Administration.FacilitiesRead)]
    [ProducesResponseType<PagedResponse<ClassroomDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ClassroomDto>>> GetClassrooms(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetClassroomsAsync(request, cancellationToken));

    [HttpPost("classrooms")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [ProducesResponseType<ClassroomDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ClassroomDto>> CreateClassroom(
        [FromBody] UpsertClassroomRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateClassroomAsync(request, cancellationToken));

    [HttpPut("classrooms/{id:guid}")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [ProducesResponseType<ClassroomDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ClassroomDto>> UpdateClassroom(
        Guid id,
        [FromBody] UpsertClassroomRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateClassroomAsync(id, request, cancellationToken));

    [HttpDelete("classrooms/{id:guid}")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteClassroom(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteClassroomAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("classrooms/import")]
    [HasPermission(Permissions.Administration.FacilitiesManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportClassrooms(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await service.ImportClassroomsAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("classrooms/export")]
    [HasPermission(Permissions.Administration.FacilitiesRead)]
    public async Task<IActionResult> ExportClassrooms(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportClassroomsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("academic-years")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    [ProducesResponseType<PagedResponse<AcademicYearDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AcademicYearDto>>> GetAcademicYears(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetAcademicYearsAsync(request, cancellationToken));

    [HttpPost("academic-years")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<AcademicYearDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AcademicYearDto>> CreateAcademicYear(
        [FromBody] UpsertAcademicYearRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateAcademicYearAsync(request, cancellationToken));

    [HttpPut("academic-years/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<AcademicYearDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AcademicYearDto>> UpdateAcademicYear(
        Guid id,
        [FromBody] UpsertAcademicYearRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateAcademicYearAsync(id, request, cancellationToken));

    [HttpDelete("academic-years/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAcademicYear(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteAcademicYearAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("academic-years/export")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    public async Task<IActionResult> ExportAcademicYears(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportAcademicYearsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("semesters")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    [ProducesResponseType<PagedResponse<SemesterDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<SemesterDto>>> GetSemesters(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetSemestersAsync(request, cancellationToken));

    [HttpPost("semesters")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<SemesterDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SemesterDto>> CreateSemester(
        [FromBody] UpsertSemesterRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateSemesterAsync(request, cancellationToken));

    [HttpPut("semesters/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<SemesterDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SemesterDto>> UpdateSemester(
        Guid id,
        [FromBody] UpsertSemesterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateSemesterAsync(id, request, cancellationToken));

    [HttpDelete("semesters/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSemester(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteSemesterAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("semesters/export")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    public async Task<IActionResult> ExportSemesters(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportSemestersAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("holidays")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    [ProducesResponseType<PagedResponse<HolidayDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<HolidayDto>>> GetHolidays(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetHolidaysAsync(request, cancellationToken));

    [HttpPost("holidays")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<HolidayDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HolidayDto>> CreateHoliday(
        [FromBody] UpsertHolidayRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateHolidayAsync(request, cancellationToken));

    [HttpPut("holidays/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<HolidayDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HolidayDto>> UpdateHoliday(
        Guid id,
        [FromBody] UpsertHolidayRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateHolidayAsync(id, request, cancellationToken));

    [HttpDelete("holidays/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHoliday(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteHolidayAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("holidays/import")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportHolidays(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await service.ImportHolidaysAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("holidays/export")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    public async Task<IActionResult> ExportHolidays(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportHolidaysAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("working-days")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    [ProducesResponseType<IReadOnlyList<WorkingDayDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkingDayDto>>> GetWorkingDays(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? campusId,
        CancellationToken cancellationToken)
        => Ok(await service.GetWorkingDaysAsync(collegeId, campusId, cancellationToken));

    [HttpPut("working-days")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<IReadOnlyList<WorkingDayDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkingDayDto>>> UpsertWorkingDays(
        [FromBody] BulkUpsertWorkingDaysRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpsertWorkingDaysAsync(request, cancellationToken));

    [HttpGet("calendar-events")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    [ProducesResponseType<PagedResponse<AcademicCalendarEventDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AcademicCalendarEventDto>>> GetCalendarEvents(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetCalendarEventsAsync(request, cancellationToken));

    [HttpPost("calendar-events")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<AcademicCalendarEventDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AcademicCalendarEventDto>> CreateCalendarEvent(
        [FromBody] UpsertAcademicCalendarEventRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateCalendarEventAsync(request, cancellationToken));

    [HttpPut("calendar-events/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType<AcademicCalendarEventDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AcademicCalendarEventDto>> UpdateCalendarEvent(
        Guid id,
        [FromBody] UpsertAcademicCalendarEventRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateCalendarEventAsync(id, request, cancellationToken));

    [HttpDelete("calendar-events/{id:guid}")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCalendarEvent(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteCalendarEventAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("calendar-events/import")]
    [HasPermission(Permissions.Administration.CalendarManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportCalendarEvents(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await service.ImportCalendarEventsAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("calendar-events/export")]
    [HasPermission(Permissions.Administration.CalendarRead)]
    public async Task<IActionResult> ExportCalendarEvents(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportCalendarEventsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
