using CollegeERP.Application.Services.Dtos;
using CollegeERP.Domain.Services;

namespace CollegeERP.Application.Services.Abstractions;

public interface IParentPortalService
{
    Task<IReadOnlyList<ParentStudentLinkDto>> GetLinkedStudentsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ParentStudentLinkDto> LinkParentToStudentAsync(LinkParentStudentRequest request, CancellationToken cancellationToken = default);
    Task<ParentPortalDashboardDto> GetDashboardAsync(Guid? studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ParentFeePaymentReceiptDto> PayFeeAsync(ParentFeePaymentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParentFacultyMessageDto>> GetFacultyMessagesAsync(Guid? studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ParentFacultyMessageDto> SendFacultyMessageAsync(CreateParentFacultyMessageRequest request, CancellationToken cancellationToken = default);
    Task<ParentFacultyMessageDto> ReplyFacultyMessageAsync(Guid messageId, ReplyParentFacultyMessageRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParentMeetingRequestDto>> GetMeetingsAsync(Guid? studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ParentMeetingRequestDto> RequestMeetingAsync(CreateParentMeetingRequest request, CancellationToken cancellationToken = default);
    Task<ParentMeetingRequestDto> RespondToMeetingAsync(Guid meetingId, RespondParentMeetingRequest request, CancellationToken cancellationToken = default);
}

public interface IStudentServicesService
{
    Task<StudentServicesSummaryDto> GetSummaryAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ServiceApprovalChainDto>> GetApprovalChainsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ServiceApprovalChainDto> UpsertApprovalChainAsync(UpsertServiceApprovalChainRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentServiceRequestDto>> GetServiceRequestsAsync(Guid? collegeId, Guid? studentId, StudentServiceType? serviceType, ServiceRequestStatus? status, CancellationToken cancellationToken = default);
    Task<StudentServiceRequestDto> SubmitServiceRequestAsync(CreateStudentServiceRequest request, CancellationToken cancellationToken = default);
    Task<StudentServiceRequestDto> DecideApprovalStepAsync(Guid requestId, DecideServiceRequestStepCommand command, CancellationToken cancellationToken = default);
    Task<StudentServiceRequestDto> VerifyDocumentAsync(Guid requestId, VerifyServiceDocumentCommand command, CancellationToken cancellationToken = default);
    Task<VerifiableCertificateDto> IssueCertificateAsync(Guid requestId, IssueVerifiableCertificateCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VerifiableCertificateDto>> GetCertificatesAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<VerifiableCertificateDto> RevokeCertificateAsync(Guid certificateId, RevokeCertificateCommand command, CancellationToken cancellationToken = default);
    Task<PublicCertificateVerificationDto> VerifyCertificateByCodeAsync(string verificationCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ServiceApprovalAuditLogDto>> GetApprovalAuditLogsAsync(Guid? collegeId, Guid? serviceRequestId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentGrievanceDto>> GetGrievancesAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<StudentGrievanceDto> SubmitGrievanceAsync(CreateGrievanceRequest request, CancellationToken cancellationToken = default);
    Task<StudentGrievanceDto> UpdateGrievanceAsync(Guid grievanceId, UpdateGrievanceRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HelpdeskTicketDto>> GetTicketsAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<HelpdeskTicketDto> CreateTicketAsync(CreateHelpdeskTicketRequest request, CancellationToken cancellationToken = default);
    Task<HelpdeskTicketDto> AddTicketCommentAsync(Guid ticketId, AddHelpdeskCommentRequest request, CancellationToken cancellationToken = default);
    Task<HelpdeskTicketDto> UpdateTicketStatusAsync(Guid ticketId, UpdateHelpdeskTicketRequest request, CancellationToken cancellationToken = default);
}
