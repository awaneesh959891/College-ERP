using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Lms.Abstractions;
using CollegeERP.Application.Lms.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/lms")]
[Produces("application/json", "application/problem+json")]
public sealed class LmsAssessmentsController(ILmsAssessmentService assessmentService) : ControllerBase
{
    [HttpGet("courses/{courseId:guid}/assignments")]
    [ProducesResponseType<IReadOnlyList<LmsAssignmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsAssignmentDto>>> GetAssignments(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await assessmentService.GetAssignmentsAsync(courseId, collegeId, enforceLearner, cancellationToken));
    }

    [HttpPost("courses/{courseId:guid}/assignments")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsAssignmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsAssignmentDto>> UpsertAssignment(
        Guid courseId,
        [FromBody] UpsertLmsAssignmentRequest request,
        CancellationToken cancellationToken)
        => Ok(await assessmentService.UpsertAssignmentAsync(courseId, request, cancellationToken));

    [HttpGet("assignments/{assignmentId:guid}/submissions")]
    [ProducesResponseType<IReadOnlyList<LmsAssignmentSubmissionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsAssignmentSubmissionDto>>> GetSubmissions(
        Guid assignmentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await assessmentService.GetAssignmentSubmissionsAsync(assignmentId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("assignments/{assignmentId:guid}/submit")]
    [ProducesResponseType<LmsAssignmentSubmissionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsAssignmentSubmissionDto>> SubmitAssignment(
        Guid assignmentId,
        [FromBody] SubmitLmsAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        return Ok(await assessmentService.SubmitAssignmentAsync(assignmentId, request, enforceSelf, cancellationToken));
    }

    [HttpPost("assignments/{assignmentId:guid}/submit-file")]
    [ProducesResponseType<LmsAssignmentSubmissionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsAssignmentSubmissionDto>> SubmitAssignmentWithFile(
        Guid assignmentId,
        IFormFile file,
        [FromForm] string? submissionText,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("A non-empty submission file is required.");
        }

        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        await using var stream = file.OpenReadStream();
        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        return Ok(await assessmentService.SubmitAssignmentWithFileAsync(
            assignmentId, collegeId, submissionText ?? string.Empty, file.FileName, contentType, stream, enforceSelf, cancellationToken));
    }

    [HttpGet("submissions/{submissionId:guid}/attachment")]
    public async Task<IActionResult> DownloadSubmissionAttachment(
        Guid submissionId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        var file = await assessmentService.DownloadSubmissionAttachmentAsync(submissionId, collegeId, enforceSelf, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("submissions/{submissionId:guid}/grade")]
    [HasPermission(Permissions.Lms.Grade)]
    [ProducesResponseType<LmsAssignmentSubmissionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsAssignmentSubmissionDto>> GradeSubmission(
        Guid submissionId,
        [FromBody] GradeLmsSubmissionRequest request,
        CancellationToken cancellationToken)
        => Ok(await assessmentService.GradeSubmissionAsync(submissionId, request, cancellationToken));

    [HttpGet("question-bank")]
    [HasPermission(Permissions.Lms.Read)]
    [ProducesResponseType<IReadOnlyList<LmsQuestionBankItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsQuestionBankItemDto>>> GetQuestionBank(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? subjectId,
        CancellationToken cancellationToken)
        => Ok(await assessmentService.GetQuestionBankAsync(collegeId, courseId, subjectId, cancellationToken));

    [HttpPost("question-bank")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsQuestionBankItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LmsQuestionBankItemDto>> CreateQuestionBankItem(
        [FromBody] CreateLmsQuestionBankItemRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await assessmentService.CreateQuestionBankItemAsync(request, cancellationToken));

    [HttpGet("courses/{courseId:guid}/quizzes")]
    [ProducesResponseType<IReadOnlyList<LmsQuizDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsQuizDto>>> GetQuizzes(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await assessmentService.GetQuizzesAsync(courseId, collegeId, enforceLearner, cancellationToken));
    }

    [HttpPost("courses/{courseId:guid}/quizzes")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsQuizDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsQuizDto>> UpsertQuiz(
        Guid courseId,
        [FromBody] UpsertLmsQuizRequest request,
        CancellationToken cancellationToken)
        => Ok(await assessmentService.UpsertQuizAsync(courseId, request, cancellationToken));

    [HttpPost("quizzes/{quizId:guid}/attempts/start")]
    [ProducesResponseType<StartQuizAttemptResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StartQuizAttemptResponseDto>> StartAttempt(
        Guid quizId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        return Ok(await assessmentService.StartQuizAttemptAsync(quizId, collegeId, enforceLearner, cancellationToken));
    }

    [HttpPost("quiz-attempts/{attemptId:guid}/submit")]
    [ProducesResponseType<LmsQuizAttemptDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsQuizAttemptDto>> SubmitAttempt(
        Guid attemptId,
        [FromBody] SubmitQuizAttemptRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        return Ok(await assessmentService.SubmitQuizAttemptAsync(attemptId, request, enforceSelf, cancellationToken));
    }

    [HttpGet("quizzes/{quizId:guid}/attempts")]
    [ProducesResponseType<IReadOnlyList<LmsQuizAttemptDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsQuizAttemptDto>>> GetAttempts(
        Guid quizId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await assessmentService.GetQuizAttemptsAsync(quizId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpGet("certificates")]
    [ProducesResponseType<IReadOnlyList<LmsCompletionCertificateDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsCompletionCertificateDto>>> GetCertificates(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await assessmentService.GetCertificatesAsync(collegeId, courseId, studentId, enforceSelf, cancellationToken));
    }

    [HttpPost("courses/{courseId:guid}/certificates/issue")]
    [ProducesResponseType<LmsCompletionCertificateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsCompletionCertificateDto>> IssueCertificate(
        Guid courseId,
        [FromBody] EnrollLmsStudentRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Grade, Permissions.Lms.Learn);
        return Ok(await assessmentService.IssueCompletionCertificateAsync(courseId, request, enforceSelf, cancellationToken));
    }

    [HttpGet("certificates/{certificateNumber}/verify")]
    [ProducesResponseType<LmsCompletionCertificateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsCompletionCertificateDto>> VerifyCertificate(
        string certificateNumber,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await assessmentService.VerifyCertificateAsync(certificateNumber, collegeId, cancellationToken));

    [HttpGet("analytics")]
    [HasPermission(Permissions.Lms.Read)]
    [ProducesResponseType<LmsAnalyticsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsAnalyticsDto>> GetAnalytics(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await assessmentService.GetAnalyticsAsync(collegeId, cancellationToken));

    [HttpGet("analytics/export")]
    [HasPermission(Permissions.Lms.Read)]
    public async Task<IActionResult> ExportAnalytics(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await assessmentService.ExportAnalyticsAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private bool ResolveStaffOrLearnerScope(string staffPermission, string learnerPermission)
    {
        if (User.HasClaim("perm", staffPermission))
        {
            return false;
        }

        if (User.HasClaim("perm", learnerPermission))
        {
            return true;
        }

        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{learnerPermission}'.");
    }
}
