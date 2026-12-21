using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Services.Abstractions;
using CollegeERP.Application.Services.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/student-services")]
[Produces("application/json", "application/problem+json")]
public sealed class StudentServicesController(IStudentServicesService studentServicesService) : ControllerBase
{
    [HttpGet("summary")]
    [HasPermission(Permissions.StudentServices.Read, Permissions.StudentServices.Self)]
    [ProducesResponseType<StudentServicesSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentServicesSummaryDto>> GetSummary(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.GetSummaryAsync(collegeId, cancellationToken));

    [HttpGet("approval-chains")]
    [HasPermission(Permissions.StudentServices.Read, Permissions.StudentServices.Self)]
    [ProducesResponseType<IReadOnlyList<ServiceApprovalChainDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceApprovalChainDto>>> GetApprovalChains(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.GetApprovalChainsAsync(collegeId, cancellationToken));

    [HttpPost("approval-chains")]
    [HasPermission(Permissions.StudentServices.Manage)]
    [ProducesResponseType<ServiceApprovalChainDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ServiceApprovalChainDto>> UpsertApprovalChain(
        [FromBody] UpsertServiceApprovalChainRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await studentServicesService.UpsertApprovalChainAsync(request, cancellationToken));

    [HttpGet("requests")]
    [HasPermission(Permissions.StudentServices.Read, Permissions.StudentServices.Self)]
    [ProducesResponseType<IReadOnlyList<StudentServiceRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentServiceRequestDto>>> GetRequests(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        [FromQuery] StudentServiceType? serviceType,
        [FromQuery] ServiceRequestStatus? status,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.GetServiceRequestsAsync(collegeId, studentId, serviceType, status, cancellationToken));

    [HttpPost("requests")]
    [HasPermission(Permissions.StudentServices.Self, Permissions.StudentServices.Manage)]
    [ProducesResponseType<StudentServiceRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentServiceRequestDto>> SubmitRequest(
        [FromBody] CreateStudentServiceRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await studentServicesService.SubmitServiceRequestAsync(request, cancellationToken));

    [HttpPost("requests/{requestId:guid}/decide")]
    [HasPermission(Permissions.StudentServices.Approve)]
    [ProducesResponseType<StudentServiceRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentServiceRequestDto>> DecideStep(
        Guid requestId,
        [FromBody] DecideServiceRequestStepCommand command,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.DecideApprovalStepAsync(requestId, command, cancellationToken));

    [HttpPost("requests/{requestId:guid}/verify-document")]
    [HasPermission(Permissions.StudentServices.Approve, Permissions.StudentServices.Manage)]
    [ProducesResponseType<StudentServiceRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentServiceRequestDto>> VerifyDocument(
        Guid requestId,
        [FromBody] VerifyServiceDocumentCommand command,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.VerifyDocumentAsync(requestId, command, cancellationToken));

    [HttpPost("requests/{requestId:guid}/issue-certificate")]
    [HasPermission(Permissions.StudentServices.Manage, Permissions.StudentServices.Approve)]
    [ProducesResponseType<VerifiableCertificateDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<VerifiableCertificateDto>> IssueCertificate(
        Guid requestId,
        [FromBody] IssueVerifiableCertificateCommand command,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await studentServicesService.IssueCertificateAsync(requestId, command, cancellationToken));

    [HttpGet("certificates")]
    [HasPermission(Permissions.StudentServices.Read, Permissions.StudentServices.Self)]
    [ProducesResponseType<IReadOnlyList<VerifiableCertificateDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VerifiableCertificateDto>>> GetCertificates(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.GetCertificatesAsync(collegeId, studentId, cancellationToken));

    [HttpPost("certificates/{certificateId:guid}/revoke")]
    [HasPermission(Permissions.StudentServices.Manage)]
    [ProducesResponseType<VerifiableCertificateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<VerifiableCertificateDto>> RevokeCertificate(
        Guid certificateId,
        [FromBody] RevokeCertificateCommand command,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.RevokeCertificateAsync(certificateId, command, cancellationToken));

    [HttpGet("certificates/verify/{verificationCode}")]
    [AllowAnonymous]
    [ProducesResponseType<PublicCertificateVerificationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicCertificateVerificationDto>> VerifyCertificateByCode(
        string verificationCode,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.VerifyCertificateByCodeAsync(verificationCode, cancellationToken));

    [HttpGet("audit-logs")]
    [HasPermission(Permissions.StudentServices.Read, Permissions.StudentServices.Self)]
    [ProducesResponseType<IReadOnlyList<ServiceApprovalAuditLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceApprovalAuditLogDto>>> GetAuditLogs(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? serviceRequestId,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.GetApprovalAuditLogsAsync(collegeId, serviceRequestId, cancellationToken));

    [HttpGet("grievances")]
    [HasPermission(Permissions.StudentServices.Read, Permissions.StudentServices.Self)]
    [ProducesResponseType<IReadOnlyList<StudentGrievanceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentGrievanceDto>>> GetGrievances(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.GetGrievancesAsync(collegeId, studentId, cancellationToken));

    [HttpPost("grievances")]
    [HasPermission(Permissions.StudentServices.Self, Permissions.StudentServices.Manage)]
    [ProducesResponseType<StudentGrievanceDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentGrievanceDto>> SubmitGrievance(
        [FromBody] CreateGrievanceRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await studentServicesService.SubmitGrievanceAsync(request, cancellationToken));

    [HttpPut("grievances/{grievanceId:guid}")]
    [HasPermission(Permissions.StudentServices.Manage, Permissions.StudentServices.Approve)]
    [ProducesResponseType<StudentGrievanceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentGrievanceDto>> UpdateGrievance(
        Guid grievanceId,
        [FromBody] UpdateGrievanceRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.UpdateGrievanceAsync(grievanceId, request, cancellationToken));

    [HttpGet("tickets")]
    [HasPermission(Permissions.StudentServices.Read, Permissions.StudentServices.Self)]
    [ProducesResponseType<IReadOnlyList<HelpdeskTicketDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HelpdeskTicketDto>>> GetTickets(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.GetTicketsAsync(collegeId, studentId, cancellationToken));

    [HttpPost("tickets")]
    [HasPermission(Permissions.StudentServices.Self, Permissions.StudentServices.Manage)]
    [ProducesResponseType<HelpdeskTicketDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HelpdeskTicketDto>> CreateTicket(
        [FromBody] CreateHelpdeskTicketRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await studentServicesService.CreateTicketAsync(request, cancellationToken));

    [HttpPost("tickets/{ticketId:guid}/comments")]
    [HasPermission(Permissions.StudentServices.Self, Permissions.StudentServices.Manage)]
    [ProducesResponseType<HelpdeskTicketDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HelpdeskTicketDto>> AddTicketComment(
        Guid ticketId,
        [FromBody] AddHelpdeskCommentRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.AddTicketCommentAsync(ticketId, request, cancellationToken));

    [HttpPut("tickets/{ticketId:guid}")]
    [HasPermission(Permissions.StudentServices.Manage)]
    [ProducesResponseType<HelpdeskTicketDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HelpdeskTicketDto>> UpdateTicketStatus(
        Guid ticketId,
        [FromBody] UpdateHelpdeskTicketRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await studentServicesService.UpdateTicketStatusAsync(ticketId, request, cancellationToken));
}
