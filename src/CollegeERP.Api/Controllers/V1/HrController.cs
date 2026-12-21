using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Hr.Abstractions;
using CollegeERP.Application.Hr.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/hr")]
[Produces("application/json", "application/problem+json")]
public sealed class HrController(IHrCoreService hrCoreService) : ControllerBase
{
    [HttpGet("departments")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<IReadOnlyList<HrDepartmentSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrDepartmentSummaryDto>>> GetDepartmentsSummary(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.GetDepartmentsSummaryAsync(collegeId, cancellationToken));

    [HttpGet("designations")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<IReadOnlyList<HrDesignationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrDesignationDto>>> GetDesignations(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.GetDesignationsAsync(collegeId, cancellationToken));

    [HttpPost("designations")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrDesignationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrDesignationDto>> CreateDesignation(
        [FromBody] CreateHrDesignationRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hrCoreService.CreateDesignationAsync(request, cancellationToken));

    [HttpGet("employees")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<IReadOnlyList<HrEmployeeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrEmployeeDto>>> GetEmployees(
        [FromQuery] Guid? collegeId,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.GetEmployeesAsync(collegeId, search, cancellationToken));

    [HttpPost("employees")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrEmployeeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrEmployeeDto>> OnboardEmployee(
        [FromBody] OnboardEmployeeRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hrCoreService.OnboardEmployeeAsync(request, cancellationToken));

    [HttpPut("employees/{employeeId:guid}")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrEmployeeDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrEmployeeDto>> UpdateEmployee(
        Guid employeeId,
        [FromBody] UpdateEmployeeRequest request,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.UpdateEmployeeAsync(employeeId, request, cancellationToken));

    [HttpGet("leave-policies")]
    [ProducesResponseType<IReadOnlyList<HrLeavePolicyDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrLeavePolicyDto>>> GetLeavePolicies(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        EnsureStaffOrSelf(Permissions.Hr.Read);
        return Ok(await hrCoreService.GetLeavePoliciesAsync(collegeId, cancellationToken));
    }

    [HttpPost("leave-policies")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrLeavePolicyDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrLeavePolicyDto>> CreateLeavePolicy(
        [FromBody] CreateHrLeavePolicyRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hrCoreService.CreateLeavePolicyAsync(request, cancellationToken));

    [HttpGet("leave-requests")]
    [ProducesResponseType<IReadOnlyList<HrLeaveRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrLeaveRequestDto>>> GetLeaveRequests(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Read);
        return Ok(await hrCoreService.GetLeaveRequestsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("leave-requests")]
    [ProducesResponseType<HrLeaveRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrLeaveRequestDto>> CreateLeaveRequest(
        [FromBody] CreateHrLeaveRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Manage);
        return Created(string.Empty, await hrCoreService.CreateLeaveRequestAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("leave-requests/{leaveRequestId:guid}/review")]
    [HasPermission(Permissions.Hr.Approve)]
    [ProducesResponseType<HrLeaveRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrLeaveRequestDto>> ReviewLeaveRequest(
        Guid leaveRequestId,
        [FromBody] ReviewHrLeaveRequest request,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.ReviewLeaveRequestAsync(leaveRequestId, request, cancellationToken));

    [HttpGet("attendance")]
    [ProducesResponseType<IReadOnlyList<HrAttendanceRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrAttendanceRecordDto>>> GetAttendance(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? employeeId,
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Read);
        return Ok(await hrCoreService.GetAttendanceAsync(collegeId, employeeId, year, month, enforceSelf, cancellationToken));
    }

    [HttpPost("attendance")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrAttendanceRecordDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrAttendanceRecordDto>> RecordAttendance(
        [FromBody] RecordHrAttendanceRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await hrCoreService.RecordAttendanceAsync(request, cancellationToken));

    [HttpGet("employees/{employeeId:guid}/documents")]
    [ProducesResponseType<IReadOnlyList<HrEmployeeDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrEmployeeDocumentDto>>> GetEmployeeDocuments(
        Guid employeeId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Read);
        return Ok(await hrCoreService.GetEmployeeDocumentsAsync(employeeId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("employees/{employeeId:guid}/documents")]
    [HasPermission(Permissions.Hr.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<HrEmployeeDocumentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrEmployeeDocumentDto>> UploadEmployeeDocument(
        Guid employeeId,
        [FromQuery] Guid? collegeId,
        [FromForm] string documentType,
        [FromForm] string title,
        [FromForm] DateOnly? expiryDate,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var dto = await hrCoreService.UploadEmployeeDocumentAsync(
            employeeId, collegeId, documentType, title, expiryDate, file.FileName, file.ContentType, stream, cancellationToken);
        return Created(string.Empty, dto);
    }

    [HttpGet("documents/{documentId:guid}/download")]
    public async Task<IActionResult> DownloadEmployeeDocument(
        Guid documentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Read);
        var file = await hrCoreService.DownloadEmployeeDocumentAsync(documentId, collegeId, enforceSelf, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("documents/{documentId:guid}/verify")]
    [HasPermission(Permissions.Hr.Approve)]
    [ProducesResponseType<HrEmployeeDocumentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrEmployeeDocumentDto>> VerifyEmployeeDocument(
        Guid documentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.VerifyEmployeeDocumentAsync(documentId, collegeId, cancellationToken));

    [HttpGet("exits")]
    [ProducesResponseType<IReadOnlyList<HrExitRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrExitRequestDto>>> GetExitRequests(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Read);
        return Ok(await hrCoreService.GetExitRequestsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("exits")]
    [ProducesResponseType<HrExitRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrExitRequestDto>> CreateExitRequest(
        [FromBody] CreateHrExitRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Manage);
        return Created(string.Empty, await hrCoreService.CreateExitRequestAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("exits/{exitRequestId:guid}/approve")]
    [HasPermission(Permissions.Hr.Approve)]
    [ProducesResponseType<HrExitRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrExitRequestDto>> ApproveExitRequest(
        Guid exitRequestId,
        [FromBody] ApproveHrExitRequest request,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.ApproveExitRequestAsync(exitRequestId, request, cancellationToken));

    [HttpPost("exits/{exitRequestId:guid}/clearances")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrExitRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrExitRequestDto>> UpdateExitClearance(
        Guid exitRequestId,
        [FromBody] UpdateHrExitClearanceRequest request,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.UpdateExitClearanceAsync(exitRequestId, request, cancellationToken));

    [HttpGet("reports")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<HrReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrReportDto>> GetReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await hrCoreService.GetReportAsync(collegeId, cancellationToken));

    [HttpGet("reports/export")]
    [HasPermission(Permissions.Hr.Read)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await hrCoreService.ExportReportAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private bool EnsureStaffOrSelf(string staffPermission)
    {
        if (User.HasClaim("perm", staffPermission)) return false;
        if (User.HasClaim("perm", Permissions.Hr.Self)) return true;
        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{Permissions.Hr.Self}'.");
    }
}
