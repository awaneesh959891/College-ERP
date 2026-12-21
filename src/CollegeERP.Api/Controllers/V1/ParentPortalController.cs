using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Services.Abstractions;
using CollegeERP.Application.Services.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/parent-portal")]
[Produces("application/json", "application/problem+json")]
public sealed class ParentPortalController(IParentPortalService parentPortalService) : ControllerBase
{
    [HttpGet("linked-students")]
    [HasPermission(Permissions.ParentPortal.Portal, Permissions.ParentPortal.Manage)]
    [ProducesResponseType<IReadOnlyList<ParentStudentLinkDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ParentStudentLinkDto>>> GetLinkedStudents(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await parentPortalService.GetLinkedStudentsAsync(collegeId, cancellationToken));

    [HttpPost("links")]
    [HasPermission(Permissions.ParentPortal.Manage)]
    [ProducesResponseType<ParentStudentLinkDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ParentStudentLinkDto>> LinkParentToStudent(
        [FromBody] LinkParentStudentRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await parentPortalService.LinkParentToStudentAsync(request, cancellationToken));

    [HttpGet("dashboard")]
    [HasPermission(Permissions.ParentPortal.Portal, Permissions.ParentPortal.Manage)]
    [ProducesResponseType<ParentPortalDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ParentPortalDashboardDto>> GetDashboard(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await parentPortalService.GetDashboardAsync(studentId, collegeId, cancellationToken));

    [HttpPost("payments")]
    [HasPermission(Permissions.ParentPortal.Portal, Permissions.ParentPortal.Manage)]
    [ProducesResponseType<ParentFeePaymentReceiptDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ParentFeePaymentReceiptDto>> PayFee(
        [FromBody] ParentFeePaymentRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await parentPortalService.PayFeeAsync(request, cancellationToken));

    [HttpGet("messages")]
    [HasPermission(Permissions.ParentPortal.Portal, Permissions.ParentPortal.Manage)]
    [ProducesResponseType<IReadOnlyList<ParentFacultyMessageDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ParentFacultyMessageDto>>> GetMessages(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await parentPortalService.GetFacultyMessagesAsync(studentId, collegeId, cancellationToken));

    [HttpPost("messages")]
    [HasPermission(Permissions.ParentPortal.Portal, Permissions.ParentPortal.Manage)]
    [ProducesResponseType<ParentFacultyMessageDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ParentFacultyMessageDto>> SendMessage(
        [FromBody] CreateParentFacultyMessageRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await parentPortalService.SendFacultyMessageAsync(request, cancellationToken));

    [HttpPost("messages/{messageId:guid}/reply")]
    [HasPermission(Permissions.ParentPortal.Manage)]
    [ProducesResponseType<ParentFacultyMessageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ParentFacultyMessageDto>> ReplyMessage(
        Guid messageId,
        [FromBody] ReplyParentFacultyMessageRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await parentPortalService.ReplyFacultyMessageAsync(messageId, request, cancellationToken));

    [HttpGet("meetings")]
    [HasPermission(Permissions.ParentPortal.Portal, Permissions.ParentPortal.Manage)]
    [ProducesResponseType<IReadOnlyList<ParentMeetingRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ParentMeetingRequestDto>>> GetMeetings(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await parentPortalService.GetMeetingsAsync(studentId, collegeId, cancellationToken));

    [HttpPost("meetings")]
    [HasPermission(Permissions.ParentPortal.Portal, Permissions.ParentPortal.Manage)]
    [ProducesResponseType<ParentMeetingRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ParentMeetingRequestDto>> RequestMeeting(
        [FromBody] CreateParentMeetingRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await parentPortalService.RequestMeetingAsync(request, cancellationToken));

    [HttpPost("meetings/{meetingId:guid}/respond")]
    [HasPermission(Permissions.ParentPortal.Manage)]
    [ProducesResponseType<ParentMeetingRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ParentMeetingRequestDto>> RespondToMeeting(
        Guid meetingId,
        [FromBody] RespondParentMeetingRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await parentPortalService.RespondToMeetingAsync(meetingId, request, cancellationToken));
}
