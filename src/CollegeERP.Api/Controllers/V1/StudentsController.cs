using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Students.Abstractions;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/students")]
[Produces("application/json", "application/problem+json")]
public sealed class StudentsController(IStudentDirectoryService directoryService) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<PagedResponse<StudentListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<StudentListItemDto>>> GetStudents(
        [FromQuery] StudentFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.GetStudentsAsync(request, cancellationToken));

    [HttpGet("analytics")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<StudentAnalyticsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentAnalyticsDto>> GetAnalytics(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await directoryService.GetAnalyticsAsync(collegeId, cancellationToken));

    [HttpGet("export")]
    [HasPermission(Permissions.Students.Read)]
    public async Task<IActionResult> ExportStudents(
        [FromQuery] StudentFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await directoryService.ExportStudentsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("import")]
    [HasPermission(Permissions.Students.Manage)]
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
        return Ok(await directoryService.BulkImportStudentsAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("{studentId:guid}")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> GetStudentDetail(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await directoryService.GetStudentDetailAsync(studentId, collegeId, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentDetailDto>> CreateStudent(
        [FromBody] CreateStudentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await directoryService.CreateStudentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetStudentDetail), new { studentId = created.Id }, created);
    }

    [HttpPut("{studentId:guid}/personal")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> UpdatePersonalInfo(
        Guid studentId,
        [FromBody] UpdateStudentPersonalRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpdatePersonalInfoAsync(studentId, request, cancellationToken));

    [HttpPut("{studentId:guid}/enrollment")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> UpdateEnrollment(
        Guid studentId,
        [FromBody] UpdateStudentEnrollmentRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpdateEnrollmentAsync(studentId, request, cancellationToken));

    [HttpPut("{studentId:guid}/campus-services")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> UpdateCampusServices(
        Guid studentId,
        [FromBody] UpdateStudentCampusServicesRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpdateCampusServicesAsync(studentId, request, cancellationToken));

    [HttpPut("{studentId:guid}/link-user")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> LinkUser(
        Guid studentId,
        [FromBody] LinkStudentUserRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.LinkUserAsync(studentId, request, cancellationToken));

    [HttpDelete("{studentId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteStudent(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteStudentAsync(studentId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{studentId:guid}/guardians")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentGuardianDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentGuardianDto>> UpsertGuardian(
        Guid studentId,
        [FromBody] UpsertStudentGuardianRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpsertGuardianAsync(studentId, request, cancellationToken));

    [HttpDelete("{studentId:guid}/guardians/{guardianId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteGuardian(
        Guid studentId,
        Guid guardianId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteGuardianAsync(studentId, guardianId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{studentId:guid}/emergency-contacts")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentEmergencyContactDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentEmergencyContactDto>> UpsertEmergencyContact(
        Guid studentId,
        [FromBody] UpsertStudentEmergencyContactRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpsertEmergencyContactAsync(studentId, request, cancellationToken));

    [HttpDelete("{studentId:guid}/emergency-contacts/{contactId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteEmergencyContact(
        Guid studentId,
        Guid contactId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteEmergencyContactAsync(studentId, contactId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{studentId:guid}/academic-history")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentAcademicHistoryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentAcademicHistoryDto>> UpsertAcademicHistory(
        Guid studentId,
        [FromBody] UpsertStudentAcademicHistoryRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpsertAcademicHistoryAsync(studentId, request, cancellationToken));

    [HttpDelete("{studentId:guid}/academic-history/{historyId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAcademicHistory(
        Guid studentId,
        Guid historyId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteAcademicHistoryAsync(studentId, historyId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{studentId:guid}/documents")]
    [HasPermission(Permissions.Students.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<StudentDocumentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentDocumentDto>> UploadDocument(
        Guid studentId,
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
            studentId, collegeId, documentCategory, documentName, expiresOn,
            file.FileName, file.ContentType ?? "application/octet-stream", stream, cancellationToken);

        return Created(string.Empty, doc);
    }

    [HttpPut("documents/{documentId:guid}/verify")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentDocumentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDocumentDto>> VerifyDocument(
        Guid documentId,
        [FromBody] VerifyStudentDocumentRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.VerifyDocumentAsync(documentId, request, cancellationToken));

    [HttpGet("documents/{documentId:guid}/download")]
    [HasPermission(Permissions.Students.Read)]
    public async Task<IActionResult> DownloadDocument(
        Guid documentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await directoryService.DownloadDocumentAsync(documentId, collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpDelete("documents/{documentId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDocument(
        Guid documentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await directoryService.DeleteDocumentAsync(documentId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{studentId:guid}/id-cards")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentIdCardDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentIdCardDto>> IssueIdCard(
        Guid studentId,
        [FromBody] IssueStudentIdCardRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await directoryService.IssueIdCardAsync(studentId, request, cancellationToken));

    [HttpPut("id-cards/{cardId:guid}/status")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentIdCardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentIdCardDto>> UpdateIdCardStatus(
        Guid cardId,
        [FromBody] UpdateStudentIdCardStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(await directoryService.UpdateIdCardStatusAsync(cardId, request, cancellationToken));
}
