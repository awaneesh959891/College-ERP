using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Placement.Abstractions;
using CollegeERP.Application.Placement.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/placement")]
[Produces("application/json", "application/problem+json")]
public sealed class PlacementController(IPlacementService placementService) : ControllerBase
{
    [HttpGet("companies")]
    [HasPermission(Permissions.Placement.Read)]
    [ProducesResponseType<IReadOnlyList<PlacementCompanyDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlacementCompanyDto>>> GetCompanies(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await placementService.GetCompaniesAsync(collegeId, cancellationToken));

    [HttpPost("companies")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<PlacementCompanyDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlacementCompanyDto>> CreateCompany(
        [FromBody] CreatePlacementCompanyRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await placementService.CreateCompanyAsync(request, cancellationToken));

    [HttpPost("companies/{companyId:guid}/recruiters")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<PlacementRecruiterDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlacementRecruiterDto>> AddRecruiter(
        Guid companyId,
        [FromBody] CreatePlacementRecruiterRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await placementService.AddRecruiterAsync(companyId, request, cancellationToken));

    [HttpGet("drives")]
    [HasPermission(Permissions.Placement.Read)]
    [ProducesResponseType<IReadOnlyList<PlacementDriveDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlacementDriveDto>>> GetDrives(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await placementService.GetDrivesAsync(collegeId, cancellationToken));

    [HttpPost("drives")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<PlacementDriveDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlacementDriveDto>> CreateDrive(
        [FromBody] CreatePlacementDriveRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await placementService.CreateDriveAsync(request, cancellationToken));

    [HttpGet("drives/{driveId:guid}/eligibility")]
    [ProducesResponseType<DriveEligibilityCheckDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DriveEligibilityCheckDto>> CheckDriveEligibility(
        Guid driveId,
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Manage);
        return Ok(await placementService.CheckDriveEligibilityAsync(driveId, studentId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpGet("resumes")]
    [ProducesResponseType<IReadOnlyList<StudentResumeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentResumeDto>>> GetResumes(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Read);
        return Ok(await placementService.GetResumesAsync(collegeId, studentId, enforceSelf, cancellationToken));
    }

    [HttpPost("resumes")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<StudentResumeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentResumeDto>> UploadResume(
        [FromQuery] Guid? collegeId,
        [FromForm] Guid? studentId,
        [FromForm] string title,
        [FromForm] string? skillsCsv,
        [FromForm] string? portfolioUrl,
        [FromForm] bool isDefault,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Manage);
        await using var stream = file.OpenReadStream();
        var dto = await placementService.UploadResumeAsync(
            collegeId, studentId, title, skillsCsv, portfolioUrl, isDefault, file.FileName, file.ContentType, stream, enforceSelf, cancellationToken);
        return Created(string.Empty, dto);
    }

    [HttpGet("resumes/{resumeId:guid}/download")]
    public async Task<IActionResult> DownloadResume(
        Guid resumeId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Read);
        var file = await placementService.DownloadResumeAsync(resumeId, collegeId, enforceSelf, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("applications")]
    [ProducesResponseType<IReadOnlyList<PlacementApplicationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlacementApplicationDto>>> GetApplications(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? driveId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Read);
        return Ok(await placementService.GetApplicationsAsync(collegeId, driveId, enforceSelf, cancellationToken));
    }

    [HttpPost("applications")]
    [ProducesResponseType<PlacementApplicationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlacementApplicationDto>> SubmitApplication(
        [FromBody] SubmitPlacementApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Manage);
        return Created(string.Empty, await placementService.SubmitApplicationAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("applications/{applicationId:guid}/advance")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<PlacementApplicationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementApplicationDto>> AdvanceApplicationStage(
        Guid applicationId,
        [FromBody] AdvancePlacementApplicationRequest request,
        CancellationToken cancellationToken)
        => Ok(await placementService.AdvanceApplicationStageAsync(applicationId, request, cancellationToken));

    [HttpGet("interviews")]
    [ProducesResponseType<IReadOnlyList<PlacementInterviewScheduleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlacementInterviewScheduleDto>>> GetInterviews(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? driveId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Read);
        return Ok(await placementService.GetInterviewsAsync(collegeId, driveId, enforceSelf, cancellationToken));
    }

    [HttpPost("interviews")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<PlacementInterviewScheduleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlacementInterviewScheduleDto>> ScheduleInterview(
        [FromBody] ScheduleInterviewRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await placementService.ScheduleInterviewAsync(request, cancellationToken));

    [HttpPost("interviews/{interviewId:guid}/outcome")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<PlacementInterviewScheduleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementInterviewScheduleDto>> RecordInterviewOutcome(
        Guid interviewId,
        [FromBody] RecordInterviewOutcomeRequest request,
        CancellationToken cancellationToken)
        => Ok(await placementService.RecordInterviewOutcomeAsync(interviewId, request, cancellationToken));

    [HttpGet("offers")]
    [ProducesResponseType<IReadOnlyList<PlacementOfferLetterDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlacementOfferLetterDto>>> GetOfferLetters(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Read);
        return Ok(await placementService.GetOfferLettersAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("offers")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<PlacementOfferLetterDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlacementOfferLetterDto>> IssueOfferLetter(
        [FromBody] IssueOfferLetterRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await placementService.IssueOfferLetterAsync(request, cancellationToken));

    [HttpPost("offers/{offerId:guid}/document")]
    [HasPermission(Permissions.Placement.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<PlacementOfferLetterDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementOfferLetterDto>> UploadOfferLetterDocument(
        Guid offerId,
        [FromQuery] Guid? collegeId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await placementService.UploadOfferLetterDocumentAsync(offerId, collegeId, file.FileName, file.ContentType, stream, cancellationToken));
    }

    [HttpGet("offers/{offerId:guid}/document")]
    public async Task<IActionResult> DownloadOfferLetterDocument(
        Guid offerId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Read);
        var file = await placementService.DownloadOfferLetterDocumentAsync(offerId, collegeId, enforceSelf, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("offers/{offerId:guid}/respond")]
    [ProducesResponseType<PlacementOfferLetterDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementOfferLetterDto>> RespondOfferLetter(
        Guid offerId,
        [FromBody] RespondOfferLetterRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Manage);
        return Ok(await placementService.RespondOfferLetterAsync(offerId, request, enforceSelf, cancellationToken));
    }

    [HttpGet("internships")]
    [ProducesResponseType<IReadOnlyList<StudentInternshipDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentInternshipDto>>> GetInternships(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Placement.Read);
        return Ok(await placementService.GetInternshipsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("internships")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<StudentInternshipDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentInternshipDto>> CreateInternship(
        [FromBody] CreateStudentInternshipRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await placementService.CreateInternshipAsync(request, cancellationToken));

    [HttpPost("internships/{internshipId:guid}/status")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<StudentInternshipDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentInternshipDto>> UpdateInternshipStatus(
        Guid internshipId,
        [FromBody] UpdateInternshipStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(await placementService.UpdateInternshipStatusAsync(internshipId, request, cancellationToken));

    [HttpGet("alumni")]
    [HasPermission(Permissions.Placement.Read)]
    [ProducesResponseType<IReadOnlyList<AlumniPlacementRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AlumniPlacementRecordDto>>> GetAlumniPlacements(
        [FromQuery] Guid? collegeId,
        [FromQuery] int? graduationYear,
        CancellationToken cancellationToken)
        => Ok(await placementService.GetAlumniPlacementsAsync(collegeId, graduationYear, cancellationToken));

    [HttpPost("alumni")]
    [HasPermission(Permissions.Placement.Manage)]
    [ProducesResponseType<AlumniPlacementRecordDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AlumniPlacementRecordDto>> CreateAlumniPlacement(
        [FromBody] CreateAlumniPlacementRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await placementService.CreateAlumniPlacementAsync(request, cancellationToken));

    [HttpGet("statistics")]
    [HasPermission(Permissions.Placement.Read)]
    [ProducesResponseType<PlacementStatisticsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlacementStatisticsDto>> GetStatistics(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await placementService.GetStatisticsAsync(collegeId, cancellationToken));

    [HttpGet("statistics/export")]
    [HasPermission(Permissions.Placement.Read)]
    public async Task<IActionResult> ExportStatistics(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await placementService.ExportStatisticsAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private bool EnsureStaffOrSelf(string staffPermission)
    {
        if (User.HasClaim("perm", staffPermission)) return false;
        if (User.HasClaim("perm", Permissions.Placement.Self)) return true;
        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{Permissions.Placement.Self}'.");
    }
}
