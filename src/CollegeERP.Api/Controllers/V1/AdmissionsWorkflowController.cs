using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Admissions.Abstractions;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/admissions")]
[Produces("application/json", "application/problem+json")]
public sealed class AdmissionsWorkflowController(IAdmissionWorkflowService workflowService) : ControllerBase
{
    [HttpGet("applications")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<PagedResponse<AdmissionApplicationListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AdmissionApplicationListItemDto>>> GetApplications(
        [FromQuery] AdmissionApplicationFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.GetApplicationsAsync(request, cancellationToken));

    [HttpGet("applications/export")]
    [HasPermission(Permissions.Admissions.Read)]
    public async Task<IActionResult> ExportApplications(
        [FromQuery] AdmissionApplicationFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await workflowService.ExportApplicationsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("applications/{id:guid}")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<AdmissionApplicationDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionApplicationDetailDto>> GetApplicationDetail(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await workflowService.GetApplicationDetailAsync(id, collegeId, cancellationToken));

    [HttpPost("applications/{applicationId:guid}/documents")]
    [HasPermission(Permissions.Admissions.Review)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5_500_000)]
    [ProducesResponseType<AdmissionDocumentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdmissionDocumentDto>> UploadDocument(
        Guid applicationId,
        [FromQuery] Guid? collegeId,
        [FromForm] string documentTypeCode,
        [FromForm] string documentName,
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("A non-empty file is required.");
        }

        await using var stream = file.OpenReadStream();
        var doc = await workflowService.UploadDocumentAsync(
            applicationId,
            collegeId,
            documentTypeCode,
            documentName,
            file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            file.Length,
            stream,
            cancellationToken);

        return Created(string.Empty, doc);
    }

    [HttpPut("documents/{documentId:guid}/verify")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<AdmissionDocumentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionDocumentDto>> VerifyDocument(
        Guid documentId,
        [FromBody] VerifyAdmissionDocumentRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.VerifyDocumentAsync(documentId, request, cancellationToken));

    [HttpGet("documents/{documentId:guid}/download")]
    [HasPermission(Permissions.Admissions.Read)]
    public async Task<IActionResult> DownloadDocument(
        Guid documentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await workflowService.DownloadDocumentAsync(documentId, collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("applications/{applicationId:guid}/evaluate-eligibility")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<AdmissionApplicationDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionApplicationDetailDto>> EvaluateEligibility(
        Guid applicationId,
        [FromBody] EvaluateEligibilityRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.EvaluateEligibilityAsync(applicationId, request, cancellationToken));

    [HttpPost("merit-list/generate")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<IReadOnlyList<MeritListEntryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MeritListEntryDto>>> GenerateMeritList(
        [FromBody] GenerateMeritListRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.GenerateMeritListAsync(request, cancellationToken));

    [HttpGet("merit-list")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<IReadOnlyList<MeritListEntryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MeritListEntryDto>>> GetMeritList(
        [FromQuery] Guid admissionCycleId,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await workflowService.GetMeritListAsync(admissionCycleId, courseId, collegeId, cancellationToken));

    [HttpPost("seat-allocations/run")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<SeatAllocationRunSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SeatAllocationRunSummaryDto>> RunSeatAllocation(
        [FromBody] RunSeatAllocationRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.RunSeatAllocationAsync(request, cancellationToken));

    [HttpPost("seat-allocations/{allocationId:guid}/promote")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<SeatAllocationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SeatAllocationDto>> PromoteWaitlisted(
        Guid allocationId,
        [FromBody] PromoteWaitlistedRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.PromoteWaitlistedAsync(allocationId, request, cancellationToken));

    [HttpPost("applications/{applicationId:guid}/advance-stage")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<AdmissionApplicationDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionApplicationDetailDto>> AdvanceStage(
        Guid applicationId,
        [FromBody] AdvanceStageRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.AdvanceStageAsync(applicationId, request, cancellationToken));

    [HttpPost("applications/{applicationId:guid}/decide")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<AdmissionApplicationDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionApplicationDetailDto>> DecideApplication(
        Guid applicationId,
        [FromBody] DecideApplicationRequest request,
        CancellationToken cancellationToken)
        => Ok(await workflowService.DecideApplicationAsync(applicationId, request, cancellationToken));

    [HttpPost("applications/{applicationId:guid}/offer-letter")]
    [HasPermission(Permissions.Admissions.Review)]
    [ProducesResponseType<AdmissionOfferLetterDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdmissionOfferLetterDto>> IssueOfferLetter(
        Guid applicationId,
        [FromBody] IssueOfferLetterRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await workflowService.IssueOfferLetterAsync(applicationId, request, cancellationToken));

    [HttpPost("applications/{applicationId:guid}/payments")]
    [HasPermission(Permissions.Admissions.Enroll)]
    [ProducesResponseType<AdmissionPaymentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdmissionPaymentDto>> RecordPayment(
        Guid applicationId,
        [FromBody] RecordAdmissionPaymentRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await workflowService.RecordPaymentAsync(applicationId, request, cancellationToken));

    [HttpPost("applications/{applicationId:guid}/enroll")]
    [HasPermission(Permissions.Admissions.Enroll)]
    [ProducesResponseType<EnrolledStudentRecordDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EnrolledStudentRecordDto>> ConfirmEnrollment(
        Guid applicationId,
        [FromBody] ConfirmEnrollmentRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await workflowService.ConfirmEnrollmentAsync(applicationId, request, cancellationToken));

    [HttpGet("reports")]
    [HasPermission(Permissions.Admissions.Read)]
    [ProducesResponseType<AdmissionReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionReportDto>> GetReport(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? admissionCycleId,
        CancellationToken cancellationToken)
        => Ok(await workflowService.GetReportAsync(collegeId, admissionCycleId, cancellationToken));

    [HttpGet("reports/export")]
    [HasPermission(Permissions.Admissions.Read)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? admissionCycleId,
        CancellationToken cancellationToken)
    {
        var file = await workflowService.ExportReportAsync(collegeId, admissionCycleId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
