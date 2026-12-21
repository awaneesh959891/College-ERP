using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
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
public sealed class LmsCoursesController(ILmsCourseService courseService) : ControllerBase
{
    [HttpGet("courses")]
    [ProducesResponseType<PagedResponse<LmsCourseListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<LmsCourseListItemDto>>> GetCourses(
        [FromQuery] LmsCourseFilterRequest request,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await courseService.GetCoursesAsync(request, enforceLearner, cancellationToken));
    }

    [HttpGet("courses/{courseId:guid}")]
    [ProducesResponseType<LmsCourseDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsCourseDetailDto>> GetCourseDetail(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await courseService.GetCourseDetailAsync(courseId, collegeId, enforceLearner, cancellationToken));
    }

    [HttpPost("courses")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsCourseDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsCourseDetailDto>> UpsertCourse(
        [FromBody] UpsertLmsCourseRequest request,
        CancellationToken cancellationToken)
        => Ok(await courseService.UpsertCourseAsync(request, cancellationToken));

    [HttpPost("courses/{courseId:guid}/publish")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsCourseListItemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsCourseListItemDto>> PublishCourse(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await courseService.PublishCourseAsync(courseId, collegeId, cancellationToken));

    [HttpGet("courses/{courseId:guid}/enrollments")]
    [HasPermission(Permissions.Lms.Read)]
    [ProducesResponseType<IReadOnlyList<LmsCourseEnrollmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsCourseEnrollmentDto>>> GetEnrollments(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await courseService.GetEnrollmentsAsync(courseId, collegeId, cancellationToken));

    [HttpPost("courses/{courseId:guid}/enroll")]
    [ProducesResponseType<LmsCourseEnrollmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsCourseEnrollmentDto>> EnrollStudent(
        Guid courseId,
        [FromBody] EnrollLmsStudentRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        return Ok(await courseService.EnrollStudentAsync(courseId, request, enforceSelf, cancellationToken));
    }

    [HttpPost("courses/{courseId:guid}/enroll-cohort")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> EnrollCohort(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await courseService.EnrollCourseCohortAsync(courseId, collegeId, cancellationToken));

    [HttpPost("courses/{courseId:guid}/enrollments/{enrollmentId:guid}/access")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsCourseEnrollmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsCourseEnrollmentDto>> SetEnrollmentAccess(
        Guid courseId,
        Guid enrollmentId,
        [FromBody] SetEnrollmentAccessRequest request,
        CancellationToken cancellationToken)
        => Ok(await courseService.SetEnrollmentAccessAsync(courseId, enrollmentId, request, cancellationToken));

    [HttpPost("courses/{courseId:guid}/modules")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsLearningModuleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsLearningModuleDto>> UpsertModule(
        Guid courseId,
        [FromBody] UpsertLmsModuleRequest request,
        CancellationToken cancellationToken)
        => Ok(await courseService.UpsertModuleAsync(courseId, request, cancellationToken));

    [HttpPost("modules/{moduleId:guid}/lessons")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsLessonDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsLessonDto>> UpsertLesson(
        Guid moduleId,
        [FromBody] UpsertLmsLessonRequest request,
        CancellationToken cancellationToken)
        => Ok(await courseService.UpsertLessonAsync(moduleId, request, cancellationToken));

    [HttpPost("lessons/{lessonId:guid}/attachment")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsLessonDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsLessonDto>> UploadLessonAttachment(
        Guid lessonId,
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("A non-empty lesson file is required.");
        }

        await using var stream = file.OpenReadStream();
        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/pdf" : file.ContentType;
        return Ok(await courseService.UploadLessonAttachmentAsync(lessonId, collegeId, file.FileName, contentType, stream, cancellationToken));
    }

    [HttpGet("lessons/{lessonId:guid}/attachment")]
    public async Task<IActionResult> DownloadLessonAttachment(
        Guid lessonId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        var file = await courseService.DownloadLessonAttachmentAsync(lessonId, collegeId, enforceLearner, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("lessons/{lessonId:guid}/progress")]
    [ProducesResponseType<LmsLessonProgressResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsLessonProgressResultDto>> RecordProgress(
        Guid lessonId,
        [FromBody] RecordLessonProgressRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        return Ok(await courseService.RecordLessonProgressAsync(lessonId, request, enforceSelf, cancellationToken));
    }

    [HttpGet("courses/{courseId:guid}/announcements")]
    [ProducesResponseType<IReadOnlyList<LmsCourseAnnouncementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsCourseAnnouncementDto>>> GetAnnouncements(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await courseService.GetAnnouncementsAsync(courseId, collegeId, enforceLearner, cancellationToken));
    }

    [HttpPost("courses/{courseId:guid}/announcements")]
    [HasPermission(Permissions.Lms.Manage)]
    [ProducesResponseType<LmsCourseAnnouncementDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LmsCourseAnnouncementDto>> CreateAnnouncement(
        Guid courseId,
        [FromBody] CreateLmsAnnouncementRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await courseService.CreateAnnouncementAsync(courseId, request, cancellationToken));

    [HttpGet("courses/{courseId:guid}/discussions")]
    [ProducesResponseType<IReadOnlyList<LmsDiscussionThreadDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsDiscussionThreadDto>>> GetDiscussions(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await courseService.GetDiscussionsAsync(courseId, collegeId, enforceLearner, cancellationToken));
    }

    [HttpPost("courses/{courseId:guid}/discussions")]
    [ProducesResponseType<LmsDiscussionThreadDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LmsDiscussionThreadDto>> CreateDiscussionThread(
        Guid courseId,
        [FromBody] CreateDiscussionThreadRequest request,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        return Created(string.Empty, await courseService.CreateDiscussionThreadAsync(courseId, request, enforceLearner, cancellationToken));
    }

    [HttpPost("discussions/{threadId:guid}/replies")]
    [ProducesResponseType<LmsDiscussionReplyDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LmsDiscussionReplyDto>> AddReply(
        Guid threadId,
        [FromBody] CreateDiscussionReplyRequest request,
        CancellationToken cancellationToken)
    {
        var enforceLearner = ResolveStaffOrLearnerScope(Permissions.Lms.Manage, Permissions.Lms.Learn);
        return Created(string.Empty, await courseService.AddDiscussionReplyAsync(threadId, request, enforceLearner, cancellationToken));
    }

    [HttpPost("discussions/replies/{replyId:guid}/endorse")]
    [HasPermission(Permissions.Lms.Grade)]
    [ProducesResponseType<LmsDiscussionReplyDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LmsDiscussionReplyDto>> EndorseReply(
        Guid replyId,
        [FromQuery] Guid? collegeId,
        [FromQuery] bool endorsed = true,
        CancellationToken cancellationToken = default)
        => Ok(await courseService.EndorseDiscussionReplyAsync(replyId, collegeId, endorsed, cancellationToken));

    [HttpGet("courses/{courseId:guid}/feedback")]
    [ProducesResponseType<IReadOnlyList<LmsFacultyFeedbackDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LmsFacultyFeedbackDto>>> GetFacultyFeedback(
        Guid courseId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrLearnerScope(Permissions.Lms.Read, Permissions.Lms.Learn);
        return Ok(await courseService.GetFacultyFeedbackAsync(courseId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("courses/{courseId:guid}/feedback")]
    [HasPermission(Permissions.Lms.Grade)]
    [ProducesResponseType<LmsFacultyFeedbackDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LmsFacultyFeedbackDto>> CreateFacultyFeedback(
        Guid courseId,
        [FromBody] CreateLmsFacultyFeedbackRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await courseService.CreateFacultyFeedbackAsync(courseId, request, cancellationToken));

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
