using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Administration.Dtos;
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
public sealed class FacultyController(IFacultyDirectoryService directoryService) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<PagedResponse<FacultyListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<FacultyListItemDto>>> GetFaculty(
        [FromQuery] FacultyFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.GetFacultyAsync(request, cancellationToken));

    [HttpGet("reports")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<FacultyReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyReportDto>> GetReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await directoryService.GetReportAsync(collegeId, cancellationToken));

    [HttpGet("reports/export")]
    [HasPermission(Permissions.Faculty.Read)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await directoryService.ExportReportAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("export")]
    [HasPermission(Permissions.Faculty.Read)]
    public async Task<IActionResult> ExportFaculty(
        [FromQuery] FacultyFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await directoryService.ExportFacultyAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("import")]
    [HasPermission(Permissions.Faculty.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> BulkImport(
        [FromQuery] Guid? collegeId,
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("A non-empty CSV file is required.");
        }

        await using var stream = file.OpenReadStream();
        return Ok(await directoryService.BulkImportFacultyAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("{facultyMemberId:guid}")]
    [HasPermission(Permissions.Faculty.Read)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDetailDto>> GetFacultyDetail(
        Guid facultyMemberId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await directoryService.GetFacultyDetailAsync(facultyMemberId, collegeId, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyDetailDto>> CreateFaculty(
        [FromBody] CreateFacultyRequest request,
        CancellationToken cancellationToken)
    {
        var created = await directoryService.CreateFacultyAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetFacultyDetail), new { facultyMemberId = created.Id }, created);
    }

    [HttpPut("{facultyMemberId:guid}/profile")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDetailDto>> UpdateProfile(
        Guid facultyMemberId,
        [FromBody] UpdateFacultyProfileRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpdateProfileAsync(facultyMemberId, request, cancellationToken));

    [HttpPut("{facultyMemberId:guid}/employment")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDetailDto>> UpdateEmployment(
        Guid facultyMemberId,
        [FromBody] UpdateFacultyEmploymentRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpdateEmploymentAsync(facultyMemberId, request, cancellationToken));

    [HttpPost("{facultyMemberId:guid}/complete-onboarding")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDetailDto>> CompleteOnboarding(
        Guid facultyMemberId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await directoryService.CompleteOnboardingAsync(facultyMemberId, collegeId, cancellationToken));

    [HttpPut("{facultyMemberId:guid}/status")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDetailDto>> UpdateStatus(
        Guid facultyMemberId,
        [FromBody] UpdateFacultyStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpdateStatusAsync(facultyMemberId, request, cancellationToken));

    [HttpPut("{facultyMemberId:guid}/link-user")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDetailDto>> LinkUser(
        Guid facultyMemberId,
        [FromBody] LinkFacultyUserRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.LinkUserAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("{facultyMemberId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteFaculty(
        Guid facultyMemberId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteFacultyAsync(facultyMemberId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{facultyMemberId:guid}/qualifications")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyQualificationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyQualificationDto>> UpsertQualification(
        Guid facultyMemberId,
        [FromBody] UpsertFacultyQualificationRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpsertQualificationAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("{facultyMemberId:guid}/qualifications/{qualificationId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteQualification(
        Guid facultyMemberId,
        Guid qualificationId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteQualificationAsync(facultyMemberId, qualificationId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{facultyMemberId:guid}/employment-history")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyEmploymentHistoryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyEmploymentHistoryDto>> UpsertEmploymentHistory(
        Guid facultyMemberId,
        [FromBody] UpsertFacultyEmploymentHistoryRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpsertEmploymentHistoryAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("{facultyMemberId:guid}/employment-history/{historyId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteEmploymentHistory(
        Guid facultyMemberId,
        Guid historyId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteEmploymentHistoryAsync(facultyMemberId, historyId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{facultyMemberId:guid}/department-assignments")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDepartmentAssignmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyDepartmentAssignmentDto>> AddDepartmentAssignment(
        Guid facultyMemberId,
        [FromBody] CreateFacultyDepartmentAssignmentRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await directoryService.AddDepartmentAssignmentAsync(facultyMemberId, request, cancellationToken));

    [HttpDelete("{facultyMemberId:guid}/department-assignments/{assignmentId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDepartmentAssignment(
        Guid facultyMemberId,
        Guid assignmentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteDepartmentAssignmentAsync(facultyMemberId, assignmentId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{facultyMemberId:guid}/documents")]
    [HasPermission(Permissions.Faculty.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<FacultyDocumentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FacultyDocumentDto>> UploadDocument(
        Guid facultyMemberId,
        [FromQuery] Guid? collegeId,
        [FromForm] string documentCategory,
        [FromForm] string documentName,
        [FromForm] DateOnly? expiresOn,
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("A non-empty file is required.");
        }

        await using var stream = file.OpenReadStream();
        var doc = await directoryService.UploadDocumentAsync(
            facultyMemberId, collegeId, documentCategory, documentName, expiresOn,
            file.FileName, file.ContentType ?? "application/octet-stream", stream, cancellationToken);
        return Created(string.Empty, doc);
    }

    [HttpPut("documents/{documentId:guid}/verify")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType<FacultyDocumentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FacultyDocumentDto>> VerifyDocument(
        Guid documentId,
        [FromBody] VerifyFacultyDocumentRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.VerifyDocumentAsync(documentId, request, cancellationToken));

    [HttpGet("documents/{documentId:guid}/download")]
    [HasPermission(Permissions.Faculty.Read)]
    public async Task<IActionResult> DownloadDocument(
        Guid documentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await directoryService.DownloadDocumentAsync(documentId, collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpDelete("documents/{documentId:guid}")]
    [HasPermission(Permissions.Faculty.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDocument(
        Guid documentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteDocumentAsync(documentId, collegeId, cancellationToken);
        return NoContent();
    }
}
