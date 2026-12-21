using CollegeERP.Domain.Services;

namespace CollegeERP.Application.Services.Dtos;

public sealed record ServiceApprovalChainStepInput(
    int StepOrder,
    string StepName,
    string ApproverRole,
    string DepartmentLabel,
    int SlaHours,
    bool IsMandatory = true);

public sealed record ServiceApprovalChainStepDto(
    Guid Id,
    int StepOrder,
    string StepName,
    string ApproverRole,
    string DepartmentLabel,
    int SlaHours,
    bool IsMandatory);

public sealed record ServiceApprovalChainDto(
    Guid Id,
    string Code,
    string Name,
    StudentServiceType ServiceType,
    string? Description,
    bool IsDefault,
    bool IsActive,
    IReadOnlyList<ServiceApprovalChainStepDto> Steps);

public sealed record UpsertServiceApprovalChainRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    StudentServiceType ServiceType,
    string? Description,
    bool IsDefault,
    bool IsActive,
    IReadOnlyList<ServiceApprovalChainStepInput> Steps);

public sealed record ServiceRequestApprovalStepDto(
    Guid Id,
    int StepOrder,
    string StepName,
    string RequiredRole,
    string DepartmentLabel,
    ApprovalStepDecision Decision,
    string? DecidedByName,
    string? DecidedByRole,
    string? Remarks,
    DateTimeOffset? DecidedAtUtc);

public sealed record StudentServiceRequestDto(
    Guid Id,
    string RequestNumber,
    Guid StudentId,
    string StudentName,
    string StudentIdNumber,
    StudentServiceType ServiceType,
    Guid ApprovalChainId,
    string ApprovalChainName,
    string Purpose,
    string? AdditionalDetails,
    string? TargetInstitutionName,
    string? DocumentReferenceName,
    string? DocumentReferenceUrl,
    ServiceRequestStatus Status,
    int CurrentStepOrder,
    int TotalSteps,
    DateTimeOffset SubmittedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    Guid? IssuedCertificateId,
    DocumentVerificationStatus VerificationStatus,
    string? VerificationNotes,
    string? VerifiedBy,
    DateTimeOffset? VerifiedAtUtc,
    IReadOnlyList<ServiceRequestApprovalStepDto> ApprovalSteps);

public sealed record CreateStudentServiceRequest(
    Guid? CollegeId,
    Guid? StudentId,
    StudentServiceType ServiceType,
    Guid? ApprovalChainId,
    string Purpose,
    string? AdditionalDetails,
    string? TargetInstitutionName,
    string? DocumentReferenceName,
    string? DocumentReferenceUrl);

public sealed record DecideServiceRequestStepCommand(
    Guid? CollegeId,
    int StepOrder,
    ApprovalStepDecision Decision,
    string? Remarks);

public sealed record VerifyServiceDocumentCommand(
    Guid? CollegeId,
    bool IsVerified,
    string? VerificationNotes);

public sealed record IssueVerifiableCertificateCommand(
    Guid? CollegeId,
    string? SummaryText,
    DateTimeOffset? ExpiresAtUtc);

public sealed record RevokeCertificateCommand(
    Guid? CollegeId,
    string Reason);

public sealed record ServiceApprovalAuditLogDto(
    Guid Id,
    Guid ServiceRequestId,
    string RequestNumber,
    int StepOrder,
    string StepName,
    string Action,
    string ActorEmail,
    string ActorRole,
    ServiceRequestStatus PreviousStatus,
    ServiceRequestStatus NewStatus,
    string? Remarks,
    DateTimeOffset OccurredAtUtc);

public sealed record VerifiableCertificateDto(
    Guid Id,
    Guid? ServiceRequestId,
    Guid StudentId,
    StudentServiceType CertificateType,
    string CertificateNumber,
    string VerificationCode,
    string QrPayloadUrl,
    string DigitalSignatureHash,
    string StudentFullName,
    string StudentIdNumber,
    string CourseName,
    string CollegeName,
    string SummaryText,
    string IssuedBy,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    bool IsRevoked,
    string? RevocationReason,
    DateTimeOffset? RevokedAtUtc,
    bool IntegrityValid);

public sealed record PublicCertificateVerificationDto(
    bool Found,
    bool IsValid,
    string StatusLabel,
    string? VerificationMessage,
    string? CertificateNumber,
    string? VerificationCode,
    StudentServiceType? CertificateType,
    string? StudentFullName,
    string? StudentIdNumber,
    string? CourseName,
    string? CollegeName,
    string? SummaryText,
    string? IssuedBy,
    DateTimeOffset? IssuedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    bool IsRevoked,
    string? RevocationReason,
    string? DigitalSignatureHash);

public sealed record StudentGrievanceDto(
    Guid Id,
    string GrievanceNumber,
    Guid StudentId,
    string StudentDisplayName,
    bool IsAnonymous,
    GrievanceCategory Category,
    GrievancePriority Priority,
    string Subject,
    string Description,
    GrievanceStatus Status,
    string? AssignedToName,
    int EscalationLevel,
    string? ResolutionNotes,
    string? ResolvedBy,
    DateTimeOffset SubmittedAtUtc,
    DateTimeOffset? ResolvedAtUtc);

public sealed record CreateGrievanceRequest(
    Guid? CollegeId,
    Guid? StudentId,
    bool IsAnonymous,
    GrievanceCategory Category,
    GrievancePriority Priority,
    string Subject,
    string Description);

public sealed record UpdateGrievanceRequest(
    Guid? CollegeId,
    GrievanceStatus Status,
    string? AssignedToName,
    bool Escalate,
    string? ResolutionNotes);

public sealed record HelpdeskTicketCommentDto(
    Guid Id,
    string AuthorName,
    string AuthorRole,
    bool IsInternalNote,
    string Body,
    DateTimeOffset CreatedAtUtc);

public sealed record HelpdeskTicketDto(
    Guid Id,
    string TicketNumber,
    Guid? StudentId,
    string RequesterName,
    HelpdeskTicketCategory Category,
    GrievancePriority Priority,
    string Subject,
    string Description,
    HelpdeskTicketStatus Status,
    string? AssignedToName,
    string? ResolutionSummary,
    DateTimeOffset OpenedAtUtc,
    DateTimeOffset? ResolvedAtUtc,
    IReadOnlyList<HelpdeskTicketCommentDto> Comments);

public sealed record CreateHelpdeskTicketRequest(
    Guid? CollegeId,
    Guid? StudentId,
    HelpdeskTicketCategory Category,
    GrievancePriority Priority,
    string Subject,
    string Description);

public sealed record AddHelpdeskCommentRequest(
    Guid? CollegeId,
    string Body,
    bool IsInternalNote = false);

public sealed record UpdateHelpdeskTicketRequest(
    Guid? CollegeId,
    HelpdeskTicketStatus Status,
    string? AssignedToName,
    string? ResolutionSummary);

public sealed record StudentServicesSummaryDto(
    string CollegeName,
    int TotalServiceRequests,
    int PendingApprovalRequests,
    int CompletedRequests,
    int IssuedCertificatesCount,
    int OpenGrievancesCount,
    int OpenHelpdeskTicketsCount);
