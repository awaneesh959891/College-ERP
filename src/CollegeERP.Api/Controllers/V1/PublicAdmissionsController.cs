using Asp.Versioning;
using CollegeERP.Application.Admissions.Abstractions;
using CollegeERP.Application.Admissions.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[AllowAnonymous]
[Route("api/v{version:apiVersion}/public/admissions")]
[Produces("application/json", "application/problem+json")]
public sealed class PublicAdmissionsController(IPublicAdmissionService publicService) : ControllerBase
{
    [HttpGet("colleges")]
    [ProducesResponseType<IReadOnlyList<PublicCollegeAnnouncementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicCollegeAnnouncementDto>>> GetColleges(
        CancellationToken cancellationToken)
        => Ok(await publicService.GetCollegeAnnouncementsAsync(cancellationToken));

    [HttpGet("colleges/{slug}")]
    [ProducesResponseType<PublicCollegePortalDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicCollegePortalDto>> GetCollegePortal(
        string slug,
        CancellationToken cancellationToken)
        => Ok(await publicService.GetCollegePortalAsync(slug, cancellationToken));

    [HttpPost("colleges/{slug}/applications")]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType<SubmitPublicApplicationResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SubmitPublicApplicationResponse>> SubmitApplication(
        string slug,
        [FromBody] SubmitPublicApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var created = await publicService.SubmitApplicationAsync(slug, request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPost("applications/{applicationId:guid}/documents")]
    [EnableRateLimiting("auth-strict")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5_500_000)]
    [ProducesResponseType<AdmissionDocumentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdmissionDocumentDto>> UploadDocument(
        Guid applicationId,
        [FromForm] string trackingAccessCode,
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
        var doc = await publicService.UploadDocumentAsync(
            applicationId,
            trackingAccessCode,
            documentTypeCode,
            documentName,
            file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            file.Length,
            stream,
            cancellationToken);

        return Created(string.Empty, doc);
    }

    [HttpGet("applications/{applicationId:guid}/documents/{documentId:guid}/download")]
    public async Task<IActionResult> DownloadDocument(
        Guid applicationId,
        Guid documentId,
        [FromQuery] string trackingAccessCode,
        CancellationToken cancellationToken)
    {
        var file = await publicService.DownloadDocumentAsync(applicationId, documentId, trackingAccessCode, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("payments")]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType<AdmissionPaymentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionPaymentDto>> RecordPayment(
        [FromBody] PublicAdmissionPaymentRequest request,
        CancellationToken cancellationToken)
        => Ok(await publicService.RecordPaymentAsync(request, cancellationToken));

    [HttpPost("track")]
    [ProducesResponseType<AdmissionApplicationDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionApplicationDetailDto>> TrackApplication(
        [FromBody] TrackPublicApplicationRequest request,
        CancellationToken cancellationToken)
        => Ok(await publicService.TrackApplicationAsync(request, cancellationToken));

    [HttpPost("offers/respond")]
    [ProducesResponseType<AdmissionOfferLetterDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdmissionOfferLetterDto>> RespondToOffer(
        [FromBody] PublicOfferResponseRequest request,
        CancellationToken cancellationToken)
        => Ok(await publicService.RespondToOfferAsync(request, cancellationToken));
}
