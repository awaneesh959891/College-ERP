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
[Route("api/v{version:apiVersion}/campus/hostel")]
[Produces("application/json", "application/problem+json")]
public sealed class HostelController(IHostelService hostelService) : ControllerBase
{
    [HttpGet("buildings")]
    [HasPermission(Permissions.Campus.HostelRead)]
    [ProducesResponseType<IReadOnlyList<HostelBuildingDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HostelBuildingDto>>> GetBuildings(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hostelService.GetBuildingsAsync(collegeId, cancellationToken));

    [HttpPost("buildings")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelBuildingDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HostelBuildingDto>> CreateBuilding(
        [FromBody] CreateHostelBuildingRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hostelService.CreateBuildingAsync(request, cancellationToken));

    [HttpGet("rooms")]
    [HasPermission(Permissions.Campus.HostelRead)]
    [ProducesResponseType<IReadOnlyList<HostelRoomDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HostelRoomDto>>> GetRooms(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? buildingId,
        CancellationToken cancellationToken)
        => Ok(await hostelService.GetRoomsAsync(collegeId, buildingId, cancellationToken));

    [HttpPost("rooms")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelRoomDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HostelRoomDto>> CreateRoom(
        [FromBody] CreateHostelRoomRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hostelService.CreateRoomAsync(request, cancellationToken));

    [HttpGet("rooms/{roomId:guid}/beds")]
    [HasPermission(Permissions.Campus.HostelRead)]
    [ProducesResponseType<IReadOnlyList<HostelBedDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HostelBedDto>>> GetRoomBeds(
        Guid roomId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hostelService.GetRoomBedsAsync(roomId, collegeId, cancellationToken));

    [HttpGet("allocations")]
    [ProducesResponseType<IReadOnlyList<HostelAllocationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HostelAllocationDto>>> GetAllocations(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrSelf(Permissions.Campus.HostelRead);
        return Ok(await hostelService.GetAllocationsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("allocations")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelAllocationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HostelAllocationDto>> AllocateBed(
        [FromBody] AllocateHostelBedRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hostelService.AllocateBedAsync(request, cancellationToken));

    [HttpPost("allocations/{allocationId:guid}/checkout")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelAllocationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HostelAllocationDto>> CheckOutAllocation(
        Guid allocationId,
        [FromBody] CheckoutHostelAllocationRequest request,
        CancellationToken cancellationToken)
        => Ok(await hostelService.CheckOutAllocationAsync(allocationId, request, cancellationToken));

    [HttpGet("visitors")]
    [HasPermission(Permissions.Campus.HostelRead)]
    [ProducesResponseType<IReadOnlyList<HostelVisitorLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HostelVisitorLogDto>>> GetVisitors(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hostelService.GetVisitorsAsync(collegeId, cancellationToken));

    [HttpPost("visitors")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelVisitorLogDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HostelVisitorLogDto>> RecordVisitor(
        [FromBody] CreateHostelVisitorRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hostelService.RecordVisitorAsync(request, cancellationToken));

    [HttpPost("visitors/{visitorId:guid}/checkout")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelVisitorLogDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HostelVisitorLogDto>> CheckOutVisitor(
        Guid visitorId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hostelService.CheckOutVisitorAsync(visitorId, collegeId, cancellationToken));

    [HttpGet("movements")]
    [HasPermission(Permissions.Campus.HostelRead)]
    [ProducesResponseType<IReadOnlyList<HostelMovementLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HostelMovementLogDto>>> GetMovements(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await hostelService.GetMovementLogsAsync(collegeId, studentId, cancellationToken));

    [HttpPost("movements")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelMovementLogDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HostelMovementLogDto>> RecordMovement(
        [FromBody] RecordHostelMovementRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hostelService.RecordMovementAsync(request, cancellationToken));

    [HttpGet("complaints")]
    [ProducesResponseType<IReadOnlyList<HostelComplaintDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HostelComplaintDto>>> GetComplaints(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrSelf(Permissions.Campus.HostelRead);
        return Ok(await hostelService.GetComplaintsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("complaints")]
    [ProducesResponseType<HostelComplaintDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HostelComplaintDto>> CreateComplaint(
        [FromBody] CreateHostelComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrSelf(Permissions.Campus.HostelManage);
        return Created(string.Empty, await hostelService.CreateComplaintAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("complaints/{complaintId:guid}/resolve")]
    [HasPermission(Permissions.Campus.HostelManage)]
    [ProducesResponseType<HostelComplaintDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HostelComplaintDto>> ResolveComplaint(
        Guid complaintId,
        [FromBody] ResolveHostelComplaintRequest request,
        CancellationToken cancellationToken)
        => Ok(await hostelService.ResolveComplaintAsync(complaintId, request, cancellationToken));

    [HttpGet("reports")]
    [HasPermission(Permissions.Campus.HostelRead)]
    [ProducesResponseType<HostelReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HostelReportDto>> GetReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hostelService.GetReportAsync(collegeId, cancellationToken));

    [HttpGet("reports/export")]
    [HasPermission(Permissions.Campus.HostelRead)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await hostelService.ExportReportAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private bool ResolveStaffOrSelf(string staffPermission)
    {
        if (User.HasClaim("perm", staffPermission)) return false;
        if (User.HasClaim("perm", Permissions.Campus.Self)) return true;
        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{Permissions.Campus.Self}'.");
    }
}
