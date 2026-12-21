using Asp.Versioning;
using CollegeERP.Api.Authorization;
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
public sealed class StudentLifecycleController(IStudentLifecycleService lifecycleService) : ControllerBase
{
    [HttpGet("{studentId:guid}/semester-registrations")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<IReadOnlyList<StudentSemesterRegistrationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentSemesterRegistrationDto>>> GetSemesterRegistrations(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.GetSemesterRegistrationsAsync(studentId, collegeId, cancellationToken));

    [HttpPost("{studentId:guid}/semester-registrations")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentSemesterRegistrationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentSemesterRegistrationDto>> RegisterSemester(
        Guid studentId,
        [FromBody] CreateSemesterRegistrationRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await lifecycleService.RegisterSemesterAsync(studentId, request, cancellationToken));

    [HttpPut("semester-registrations/{registrationId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentSemesterRegistrationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentSemesterRegistrationDto>> UpdateSemesterRegistration(
        Guid registrationId,
        [FromBody] UpdateRegistrationStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.UpdateSemesterRegistrationStatusAsync(registrationId, request, cancellationToken));

    [HttpGet("{studentId:guid}/course-registrations")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<IReadOnlyList<StudentCourseRegistrationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentCourseRegistrationDto>>> GetCourseRegistrations(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.GetCourseRegistrationsAsync(studentId, collegeId, cancellationToken));

    [HttpPost("{studentId:guid}/course-registrations")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentCourseRegistrationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentCourseRegistrationDto>> RegisterCourse(
        Guid studentId,
        [FromBody] CreateCourseRegistrationRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await lifecycleService.RegisterCourseAsync(studentId, request, cancellationToken));

    [HttpPut("course-registrations/{courseRegistrationId:guid}/academics")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentCourseRegistrationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentCourseRegistrationDto>> UpdateCourseAcademics(
        Guid courseRegistrationId,
        [FromBody] UpdateCourseAcademicsRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.UpdateCourseAcademicsAsync(courseRegistrationId, request, cancellationToken));

    [HttpDelete("course-registrations/{courseRegistrationId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DropCourse(
        Guid courseRegistrationId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await lifecycleService.DropCourseAsync(courseRegistrationId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{studentId:guid}/lifecycle-events")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<IReadOnlyList<StudentLifecycleEventDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentLifecycleEventDto>>> GetLifecycleEvents(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.GetLifecycleEventsAsync(studentId, collegeId, cancellationToken));

    [HttpPost("{studentId:guid}/promote")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> PromoteStudent(
        Guid studentId,
        [FromBody] PromoteStudentRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.PromoteStudentAsync(studentId, request, cancellationToken));

    [HttpPost("promote-batch")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<BatchPromoteResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BatchPromoteResultDto>> BatchPromote(
        [FromBody] BatchPromoteStudentsRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.BatchPromoteStudentsAsync(request, cancellationToken));

    [HttpPost("{studentId:guid}/transfer-branch")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> TransferBranch(
        Guid studentId,
        [FromBody] TransferBranchRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.TransferBranchAsync(studentId, request, cancellationToken));

    [HttpPost("{studentId:guid}/transfer-college")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> TransferCollege(
        Guid studentId,
        [FromBody] TransferCollegeRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.TransferCollegeAsync(studentId, request, cancellationToken));

    [HttpPost("{studentId:guid}/suspend")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> SuspendStudent(
        Guid studentId,
        [FromBody] SuspendStudentRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.SuspendStudentAsync(studentId, request, cancellationToken));

    [HttpPost("{studentId:guid}/reinstate")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> ReinstateStudent(
        Guid studentId,
        [FromBody] ReinstateStudentRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.ReinstateStudentAsync(studentId, request, cancellationToken));

    [HttpPost("{studentId:guid}/withdraw")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> WithdrawStudent(
        Guid studentId,
        [FromBody] WithdrawStudentRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.WithdrawStudentAsync(studentId, request, cancellationToken));

    [HttpPost("{studentId:guid}/convert-alumni")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailDto>> ConvertToAlumni(
        Guid studentId,
        [FromBody] ConvertToAlumniRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.ConvertToAlumniAsync(studentId, request, cancellationToken));

    [HttpGet("disciplinary")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<PagedResponse<StudentDisciplinaryRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<StudentDisciplinaryRecordDto>>> GetDisciplinaryRecords(
        [FromQuery] DisciplinaryFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.GetDisciplinaryRecordsAsync(request, cancellationToken));

    [HttpPost("{studentId:guid}/disciplinary")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDisciplinaryRecordDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentDisciplinaryRecordDto>> CreateDisciplinaryRecord(
        Guid studentId,
        [FromBody] CreateDisciplinaryRecordRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await lifecycleService.CreateDisciplinaryRecordAsync(studentId, request, cancellationToken));

    [HttpPut("disciplinary/{recordId:guid}")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentDisciplinaryRecordDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDisciplinaryRecordDto>> UpdateDisciplinaryRecord(
        Guid recordId,
        [FromBody] UpdateDisciplinaryRecordRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.UpdateDisciplinaryRecordAsync(recordId, request, cancellationToken));

    [HttpGet("requests")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<PagedResponse<StudentRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<StudentRequestDto>>> GetRequests(
        [FromQuery] StudentRequestFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.GetRequestsAsync(request, cancellationToken));

    [HttpPost("{studentId:guid}/requests")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentRequestDto>> CreateRequest(
        Guid studentId,
        [FromBody] CreateStudentRequestCommand command,
        CancellationToken cancellationToken)
        => Created(string.Empty, await lifecycleService.CreateRequestAsync(studentId, command, cancellationToken));

    [HttpPut("requests/{requestId:guid}")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentRequestDto>> UpdateRequestStatus(
        Guid requestId,
        [FromBody] UpdateStudentRequestStatusCommand command,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.UpdateRequestStatusAsync(requestId, command, cancellationToken));

    [HttpGet("certificates")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<PagedResponse<StudentCertificateDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<StudentCertificateDto>>> GetCertificates(
        [FromQuery] CertificateFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.GetCertificatesAsync(request, cancellationToken));

    [HttpPost("{studentId:guid}/certificates")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentCertificateDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentCertificateDto>> IssueCertificate(
        Guid studentId,
        [FromBody] IssueStudentCertificateRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await lifecycleService.IssueCertificateAsync(studentId, request, cancellationToken));

    [HttpPost("certificates/{certificateId:guid}/revoke")]
    [HasPermission(Permissions.Students.Lifecycle)]
    [ProducesResponseType<StudentCertificateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentCertificateDto>> RevokeCertificate(
        Guid certificateId,
        [FromBody] RevokeCertificateRequest request,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.RevokeCertificateAsync(certificateId, request, cancellationToken));

    [HttpGet("{studentId:guid}/communications")]
    [HasPermission(Permissions.Students.Read)]
    [ProducesResponseType<IReadOnlyList<StudentCommunicationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentCommunicationDto>>> GetCommunications(
        Guid studentId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await lifecycleService.GetCommunicationsAsync(studentId, collegeId, cancellationToken));

    [HttpPost("{studentId:guid}/communications")]
    [HasPermission(Permissions.Students.Manage)]
    [ProducesResponseType<StudentCommunicationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentCommunicationDto>> SendCommunication(
        Guid studentId,
        [FromBody] SendStudentCommunicationRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await lifecycleService.SendCommunicationAsync(studentId, request, cancellationToken));
}
