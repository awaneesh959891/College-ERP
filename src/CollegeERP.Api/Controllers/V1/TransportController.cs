using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Campus.Abstractions;
using CollegeERP.Application.Campus.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/campus/transport")]
[Produces("application/json", "application/problem+json")]
public sealed class TransportController(ITransportService transportService) : ControllerBase
{
    [HttpGet("drivers")]
    [HasPermission(Permissions.Campus.TransportRead)]
    [ProducesResponseType<IReadOnlyList<TransportDriverDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransportDriverDto>>> GetDrivers(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.GetDriversAsync(collegeId, cancellationToken));

    [HttpPost("drivers")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportDriverDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransportDriverDto>> CreateDriver(
        [FromBody] CreateTransportDriverRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await transportService.CreateDriverAsync(request, cancellationToken));

    [HttpGet("vehicles")]
    [HasPermission(Permissions.Campus.TransportRead)]
    [ProducesResponseType<IReadOnlyList<TransportVehicleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransportVehicleDto>>> GetVehicles(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.GetVehiclesAsync(collegeId, cancellationToken));

    [HttpPost("vehicles")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportVehicleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransportVehicleDto>> CreateVehicle(
        [FromBody] CreateTransportVehicleRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await transportService.CreateVehicleAsync(request, cancellationToken));

    [HttpGet("routes")]
    [HasPermission(Permissions.Campus.TransportRead)]
    [ProducesResponseType<IReadOnlyList<TransportRouteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransportRouteDto>>> GetRoutes(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.GetRoutesAsync(collegeId, cancellationToken));

    [HttpPost("routes")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportRouteDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransportRouteDto>> CreateRoute(
        [FromBody] CreateTransportRouteRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await transportService.CreateRouteAsync(request, cancellationToken));

    [HttpPost("routes/{routeId:guid}/stops")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportStopDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransportStopDto>> AddStop(
        Guid routeId,
        [FromBody] CreateTransportStopRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await transportService.AddStopAsync(routeId, request, cancellationToken));

    [HttpGet("assignments")]
    [ProducesResponseType<IReadOnlyList<TransportStudentAssignmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransportStudentAssignmentDto>>> GetAssignments(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrSelf(Permissions.Campus.TransportRead);
        return Ok(await transportService.GetAssignmentsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("assignments")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportStudentAssignmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransportStudentAssignmentDto>> AssignStudent(
        [FromBody] AssignStudentTransportRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await transportService.AssignStudentAsync(request, cancellationToken));

    [HttpPost("assignments/{assignmentId:guid}/end")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportStudentAssignmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TransportStudentAssignmentDto>> EndAssignment(
        Guid assignmentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.EndAssignmentAsync(assignmentId, collegeId, cancellationToken));

    [HttpGet("maintenance")]
    [HasPermission(Permissions.Campus.TransportRead)]
    [ProducesResponseType<IReadOnlyList<TransportVehicleMaintenanceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransportVehicleMaintenanceDto>>> GetMaintenances(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.GetMaintenancesAsync(collegeId, cancellationToken));

    [HttpPost("maintenance")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportVehicleMaintenanceDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransportVehicleMaintenanceDto>> CreateMaintenance(
        [FromBody] CreateVehicleMaintenanceRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await transportService.CreateMaintenanceAsync(request, cancellationToken));

    [HttpPost("maintenance/{maintenanceId:guid}/status")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportVehicleMaintenanceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TransportVehicleMaintenanceDto>> UpdateMaintenanceStatus(
        Guid maintenanceId,
        [FromBody] UpdateMaintenanceStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(await transportService.UpdateMaintenanceStatusAsync(maintenanceId, request, cancellationToken));

    [HttpGet("trips")]
    [HasPermission(Permissions.Campus.TransportRead)]
    [ProducesResponseType<IReadOnlyList<TransportTripScheduleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransportTripScheduleDto>>> GetTrips(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.GetTripsAsync(collegeId, cancellationToken));

    [HttpPost("trips")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<TransportTripScheduleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TransportTripScheduleDto>> CreateTrip(
        [FromBody] CreateTransportTripRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await transportService.CreateTripAsync(request, cancellationToken));

    [HttpGet("gps/fleet")]
    [HasPermission(Permissions.Campus.TransportRead)]
    [ProducesResponseType<IReadOnlyList<GpsVehicleTelemetryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GpsVehicleTelemetryDto>>> GetLiveFleetTelemetry(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.GetLiveFleetTelemetryAsync(collegeId, cancellationToken));

    [HttpPost("gps/ping")]
    [HasPermission(Permissions.Campus.TransportManage)]
    [ProducesResponseType<GpsVehicleTelemetryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GpsVehicleTelemetryDto>> PushGpsTelemetry(
        [FromBody] GpsTelemetryPingRequest request,
        CancellationToken cancellationToken)
        => Ok(await transportService.PushGpsTelemetryAsync(request, cancellationToken));

    [HttpGet("reports")]
    [HasPermission(Permissions.Campus.TransportRead)]
    [ProducesResponseType<TransportReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TransportReportDto>> GetReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await transportService.GetReportAsync(collegeId, cancellationToken));

    [HttpGet("reports/export")]
    [HasPermission(Permissions.Campus.TransportRead)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await transportService.ExportReportAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private bool ResolveStaffOrSelf(string staffPermission)
    {
        if (User.HasClaim("perm", staffPermission)) return false;
        if (User.HasClaim("perm", Permissions.Campus.Self)) return true;
        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{Permissions.Campus.Self}'.");
    }
}
