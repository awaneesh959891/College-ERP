using System.Security.Cryptography;
using System.Text;
using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Services;

public sealed class ServiceApprovalChain : AuditableEntity<Guid>, ITenantEntity
{
    private readonly List<ServiceApprovalChainStep> _steps = [];

    private ServiceApprovalChain() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public StudentServiceType ServiceType { get; private set; }
    public string? Description { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<ServiceApprovalChainStep> Steps => _steps.AsReadOnly();

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ServiceApprovalChain Create(
        Guid tenantId,
        string code,
        string name,
        StudentServiceType serviceType,
        string? description,
        bool isDefault,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        ServiceType = serviceType,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsDefault = isDefault,
        IsActive = isActive
    };

    public void UpdateMetadata(string name, string? description, bool isDefault, bool isActive)
    {
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsDefault = isDefault;
        IsActive = isActive;
    }

    public ServiceApprovalChainStep AddStep(int stepOrder, string stepName, string approverRole, string departmentLabel, int slaHours, bool isMandatory = true)
    {
        var step = ServiceApprovalChainStep.Create(TenantId, Id, stepOrder, stepName, approverRole, departmentLabel, slaHours, isMandatory);
        _steps.Add(step);
        return step;
    }

    public void ClearSteps() => _steps.Clear();
}

public sealed class ServiceApprovalChainStep : Entity<Guid>, ITenantEntity
{
    private ServiceApprovalChainStep() { }

    public Guid TenantId { get; private set; }
    public Guid ChainId { get; private set; }
    public int StepOrder { get; private set; }
    public string StepName { get; private set; } = string.Empty;
    public string ApproverRole { get; private set; } = string.Empty;
    public string DepartmentLabel { get; private set; } = string.Empty;
    public int SlaHours { get; private set; } = 24;
    public bool IsMandatory { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ServiceApprovalChainStep Create(
        Guid tenantId,
        Guid chainId,
        int stepOrder,
        string stepName,
        string approverRole,
        string departmentLabel,
        int slaHours,
        bool isMandatory = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ChainId = chainId,
        StepOrder = Math.Max(1, stepOrder),
        StepName = stepName.Trim(),
        ApproverRole = approverRole.Trim(),
        DepartmentLabel = departmentLabel.Trim(),
        SlaHours = Math.Clamp(slaHours, 1, 720),
        IsMandatory = isMandatory
    };
}

public sealed class StudentServiceRequest : AuditableEntity<Guid>, ITenantEntity
{
    private readonly List<ServiceRequestApprovalStep> _approvalSteps = [];

    private StudentServiceRequest() { }

    public Guid TenantId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public Guid StudentId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public string RequestedByName { get; private set; } = string.Empty;
    public StudentServiceType ServiceType { get; private set; }
    public Guid ApprovalChainId { get; private set; }
    public string Purpose { get; private set; } = string.Empty;
    public string? AdditionalDetails { get; private set; }
    public string? TargetInstitutionName { get; private set; }
    public string? DocumentReferenceName { get; private set; }
    public string? DocumentReferenceUrl { get; private set; }
    public ServiceRequestStatus Status { get; private set; } = ServiceRequestStatus.Submitted;
    public int CurrentStepOrder { get; private set; } = 1;
    public int TotalSteps { get; private set; } = 1;
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public Guid? IssuedCertificateId { get; private set; }
    public DocumentVerificationStatus VerificationStatus { get; private set; } = DocumentVerificationStatus.Pending;
    public string? VerificationNotes { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public IReadOnlyCollection<ServiceRequestApprovalStep> ApprovalSteps => _approvalSteps.AsReadOnly();

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentServiceRequest Create(
        Guid tenantId,
        string requestNumber,
        Guid studentId,
        Guid requestedByUserId,
        string requestedByName,
        StudentServiceType serviceType,
        Guid approvalChainId,
        string purpose,
        string? additionalDetails,
        string? targetInstitutionName,
        string? documentReferenceName,
        string? documentReferenceUrl,
        int totalSteps,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        RequestNumber = requestNumber.Trim().ToUpperInvariant(),
        StudentId = studentId,
        RequestedByUserId = requestedByUserId,
        RequestedByName = requestedByName.Trim(),
        ServiceType = serviceType,
        ApprovalChainId = approvalChainId,
        Purpose = purpose.Trim(),
        AdditionalDetails = string.IsNullOrWhiteSpace(additionalDetails) ? null : additionalDetails.Trim(),
        TargetInstitutionName = string.IsNullOrWhiteSpace(targetInstitutionName) ? null : targetInstitutionName.Trim(),
        DocumentReferenceName = string.IsNullOrWhiteSpace(documentReferenceName) ? null : documentReferenceName.Trim(),
        DocumentReferenceUrl = string.IsNullOrWhiteSpace(documentReferenceUrl) ? null : documentReferenceUrl.Trim(),
        Status = totalSteps > 0 ? ServiceRequestStatus.InReview : ServiceRequestStatus.Submitted,
        CurrentStepOrder = 1,
        TotalSteps = Math.Max(1, totalSteps),
        SubmittedAtUtc = now,
        VerificationStatus = DocumentVerificationStatus.Pending
    };

    public ServiceRequestApprovalStep AddApprovalStep(int stepOrder, string stepName, string requiredRole, string departmentLabel)
    {
        var step = ServiceRequestApprovalStep.Create(TenantId, Id, stepOrder, stepName, requiredRole, departmentLabel);
        _approvalSteps.Add(step);
        return step;
    }

    public ServiceApprovalAuditLog RecordStepDecision(
        int stepOrder,
        ApprovalStepDecision decision,
        Guid actorUserId,
        string actorEmail,
        string actorRole,
        string? remarks,
        DateTimeOffset now)
    {
        if (Status is ServiceRequestStatus.Rejected or ServiceRequestStatus.Completed or ServiceRequestStatus.Cancelled)
        {
            throw new InvalidOperationException($"Service request '{RequestNumber}' is already in terminal state '{Status}'.");
        }

        if (decision == ApprovalStepDecision.Pending)
        {
            throw new InvalidOperationException("Decision must be Approved, Rejected, or ReturnedForClarification.");
        }

        var step = _approvalSteps.FirstOrDefault(s => s.StepOrder == stepOrder)
            ?? throw new InvalidOperationException($"Approval step #{stepOrder} does not exist on request '{RequestNumber}'.");

        if (stepOrder != CurrentStepOrder)
        {
            throw new InvalidOperationException($"Sequential approval enforcement: step #{CurrentStepOrder} must be decided before step #{stepOrder}.");
        }

        var prevStatus = Status;
        step.Decide(decision, actorUserId, actorEmail, actorRole, remarks, now);

        switch (decision)
        {
            case ApprovalStepDecision.Approved:
                if (CurrentStepOrder >= TotalSteps)
                {
                    Status = ServiceRequestStatus.Approved;
                    CompletedAtUtc = now;
                }
                else
                {
                    CurrentStepOrder++;
                    Status = ServiceRequestStatus.InReview;
                }
                break;

            case ApprovalStepDecision.Rejected:
                Status = ServiceRequestStatus.Rejected;
                CompletedAtUtc = now;
                break;

            case ApprovalStepDecision.ReturnedForClarification:
                Status = ServiceRequestStatus.Submitted;
                break;
        }

        return ServiceApprovalAuditLog.Create(
            TenantId,
            Id,
            RequestNumber,
            step.StepOrder,
            step.StepName,
            $"Step{decision}",
            actorUserId,
            actorEmail,
            actorRole,
            prevStatus,
            Status,
            remarks,
            now);
    }

    public void AttachIssuedCertificate(Guid certificateId, DateTimeOffset now)
    {
        IssuedCertificateId = certificateId;
        Status = ServiceRequestStatus.Completed;
        CompletedAtUtc ??= now;
    }

    public void MarkDocumentVerified(bool isVerified, string? notes, string verifiedBy, DateTimeOffset now)
    {
        VerificationStatus = isVerified ? DocumentVerificationStatus.Verified : DocumentVerificationStatus.Rejected;
        VerificationNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        VerifiedBy = verifiedBy.Trim();
        VerifiedAtUtc = now;
        if (ServiceType == StudentServiceType.DocumentVerification)
        {
            Status = isVerified ? ServiceRequestStatus.Completed : ServiceRequestStatus.Rejected;
            CompletedAtUtc = now;
        }
    }

    public void Cancel()
    {
        if (Status == ServiceRequestStatus.Completed)
        {
            throw new InvalidOperationException("Completed service requests cannot be cancelled.");
        }
        Status = ServiceRequestStatus.Cancelled;
    }
}

public sealed class ServiceRequestApprovalStep : Entity<Guid>, ITenantEntity
{
    private ServiceRequestApprovalStep() { }

    public Guid TenantId { get; private set; }
    public Guid ServiceRequestId { get; private set; }
    public int StepOrder { get; private set; }
    public string StepName { get; private set; } = string.Empty;
    public string RequiredRole { get; private set; } = string.Empty;
    public string DepartmentLabel { get; private set; } = string.Empty;
    public ApprovalStepDecision Decision { get; private set; } = ApprovalStepDecision.Pending;
    public Guid? DecidedByUserId { get; private set; }
    public string? DecidedByName { get; private set; }
    public string? DecidedByRole { get; private set; }
    public string? Remarks { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ServiceRequestApprovalStep Create(
        Guid tenantId,
        Guid serviceRequestId,
        int stepOrder,
        string stepName,
        string requiredRole,
        string departmentLabel) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ServiceRequestId = serviceRequestId,
        StepOrder = stepOrder,
        StepName = stepName.Trim(),
        RequiredRole = requiredRole.Trim(),
        DepartmentLabel = departmentLabel.Trim(),
        Decision = ApprovalStepDecision.Pending
    };

    public void Decide(
        ApprovalStepDecision decision,
        Guid actorUserId,
        string actorName,
        string actorRole,
        string? remarks,
        DateTimeOffset now)
    {
        Decision = decision;
        DecidedByUserId = actorUserId;
        DecidedByName = actorName.Trim();
        DecidedByRole = actorRole.Trim();
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        DecidedAtUtc = now;
    }
}

public sealed class ServiceApprovalAuditLog : Entity<Guid>, ITenantEntity
{
    private ServiceApprovalAuditLog() { }

    public Guid TenantId { get; private set; }
    public Guid ServiceRequestId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public int StepOrder { get; private set; }
    public string StepName { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public Guid ActorUserId { get; private set; }
    public string ActorEmail { get; private set; } = string.Empty;
    public string ActorRole { get; private set; } = string.Empty;
    public ServiceRequestStatus PreviousStatus { get; private set; }
    public ServiceRequestStatus NewStatus { get; private set; }
    public string? Remarks { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ServiceApprovalAuditLog Create(
        Guid tenantId,
        Guid serviceRequestId,
        string requestNumber,
        int stepOrder,
        string stepName,
        string action,
        Guid actorUserId,
        string actorEmail,
        string actorRole,
        ServiceRequestStatus previousStatus,
        ServiceRequestStatus newStatus,
        string? remarks,
        DateTimeOffset occurredAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ServiceRequestId = serviceRequestId,
        RequestNumber = requestNumber.Trim().ToUpperInvariant(),
        StepOrder = stepOrder,
        StepName = stepName.Trim(),
        Action = action.Trim(),
        ActorUserId = actorUserId,
        ActorEmail = actorEmail.Trim(),
        ActorRole = actorRole.Trim(),
        PreviousStatus = previousStatus,
        NewStatus = newStatus,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
        OccurredAtUtc = occurredAtUtc
    };
}

public sealed class VerifiableStudentCertificate : AuditableEntity<Guid>, ITenantEntity
{
    private VerifiableStudentCertificate() { }

    public Guid TenantId { get; private set; }
    public Guid? ServiceRequestId { get; private set; }
    public Guid StudentId { get; private set; }
    public StudentServiceType CertificateType { get; private set; }
    public string CertificateNumber { get; private set; } = string.Empty;
    public string VerificationCode { get; private set; } = string.Empty;
    public string QrPayloadUrl { get; private set; } = string.Empty;
    public string DigitalSignatureHash { get; private set; } = string.Empty;
    public string StudentFullName { get; private set; } = string.Empty;
    public string StudentIdNumber { get; private set; } = string.Empty;
    public string CourseName { get; private set; } = string.Empty;
    public string CollegeName { get; private set; } = string.Empty;
    public string SummaryText { get; private set; } = string.Empty;
    public string IssuedBy { get; private set; } = string.Empty;
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public bool IsRevoked { get; private set; }
    public string? RevocationReason { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static VerifiableStudentCertificate Issue(
        Guid tenantId,
        Guid? serviceRequestId,
        Guid studentId,
        StudentServiceType certificateType,
        string certificateNumber,
        string verificationCode,
        string qrPayloadUrl,
        string studentFullName,
        string studentIdNumber,
        string courseName,
        string collegeName,
        string summaryText,
        string issuedBy,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset? expiresAtUtc)
    {
        var certNo = certificateNumber.Trim().ToUpperInvariant();
        var verCode = verificationCode.Trim().ToUpperInvariant();
        var digest = ComputeDigest(tenantId, studentId, certificateType, certNo, verCode, studentIdNumber.Trim(), issuedAtUtc);

        return new VerifiableStudentCertificate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ServiceRequestId = serviceRequestId,
            StudentId = studentId,
            CertificateType = certificateType,
            CertificateNumber = certNo,
            VerificationCode = verCode,
            QrPayloadUrl = qrPayloadUrl.Trim(),
            DigitalSignatureHash = digest,
            StudentFullName = studentFullName.Trim(),
            StudentIdNumber = studentIdNumber.Trim(),
            CourseName = courseName.Trim(),
            CollegeName = collegeName.Trim(),
            SummaryText = summaryText.Trim(),
            IssuedBy = issuedBy.Trim(),
            IssuedAtUtc = issuedAtUtc,
            ExpiresAtUtc = expiresAtUtc
        };
    }

    public static string ComputeDigest(
        Guid tenantId,
        Guid studentId,
        StudentServiceType certificateType,
        string certificateNumber,
        string verificationCode,
        string studentIdNumber,
        DateTimeOffset issuedAtUtc)
    {
        var payload = $"{tenantId:N}|{studentId:N}|{(int)certificateType}|{certificateNumber}|{verificationCode}|{studentIdNumber}|{issuedAtUtc.ToUnixTimeSeconds()}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    public bool VerifyIntegrity() =>
        !IsRevoked &&
        string.Equals(
            DigitalSignatureHash,
            ComputeDigest(TenantId, StudentId, CertificateType, CertificateNumber, VerificationCode, StudentIdNumber, IssuedAtUtc),
            StringComparison.OrdinalIgnoreCase);

    public void Revoke(string reason, DateTimeOffset now)
    {
        IsRevoked = true;
        RevocationReason = reason.Trim();
        RevokedAtUtc = now;
    }
}

public sealed class StudentGrievance : AuditableEntity<Guid>, ITenantEntity
{
    private StudentGrievance() { }

    public Guid TenantId { get; private set; }
    public string GrievanceNumber { get; private set; } = string.Empty;
    public Guid StudentId { get; private set; }
    public Guid SubmittedByUserId { get; private set; }
    public bool IsAnonymous { get; private set; }
    public GrievanceCategory Category { get; private set; }
    public GrievancePriority Priority { get; private set; } = GrievancePriority.Medium;
    public string Subject { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public GrievanceStatus Status { get; private set; } = GrievanceStatus.Open;
    public string? AssignedToName { get; private set; }
    public int EscalationLevel { get; private set; } = 1;
    public string? ResolutionNotes { get; private set; }
    public string? ResolvedBy { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentGrievance Create(
        Guid tenantId,
        string grievanceNumber,
        Guid studentId,
        Guid submittedByUserId,
        bool isAnonymous,
        GrievanceCategory category,
        GrievancePriority priority,
        string subject,
        string description,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        GrievanceNumber = grievanceNumber.Trim().ToUpperInvariant(),
        StudentId = studentId,
        SubmittedByUserId = submittedByUserId,
        IsAnonymous = isAnonymous,
        Category = category,
        Priority = priority,
        Subject = subject.Trim(),
        Description = description.Trim(),
        Status = GrievanceStatus.Open,
        EscalationLevel = 1,
        SubmittedAtUtc = now
    };

    public void UpdateStatus(
        GrievanceStatus status,
        string? assignedToName,
        bool escalate,
        string? resolutionNotes,
        string actor,
        DateTimeOffset now)
    {
        Status = escalate ? GrievanceStatus.Escalated : status;
        if (escalate)
        {
            EscalationLevel++;
        }
        if (!string.IsNullOrWhiteSpace(assignedToName))
        {
            AssignedToName = assignedToName.Trim();
        }
        if (!string.IsNullOrWhiteSpace(resolutionNotes))
        {
            ResolutionNotes = resolutionNotes.Trim();
        }
        if (Status is GrievanceStatus.Resolved or GrievanceStatus.Closed)
        {
            ResolvedBy = actor.Trim();
            ResolvedAtUtc ??= now;
        }
    }
}

public sealed class HelpdeskTicket : AuditableEntity<Guid>, ITenantEntity
{
    private readonly List<HelpdeskTicketComment> _comments = [];

    private HelpdeskTicket() { }

    public Guid TenantId { get; private set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public Guid? StudentId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public string RequesterName { get; private set; } = string.Empty;
    public HelpdeskTicketCategory Category { get; private set; }
    public GrievancePriority Priority { get; private set; } = GrievancePriority.Medium;
    public string Subject { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public HelpdeskTicketStatus Status { get; private set; } = HelpdeskTicketStatus.Open;
    public string? AssignedToName { get; private set; }
    public string? ResolutionSummary { get; private set; }
    public DateTimeOffset OpenedAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public IReadOnlyCollection<HelpdeskTicketComment> Comments => _comments.AsReadOnly();

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HelpdeskTicket Create(
        Guid tenantId,
        string ticketNumber,
        Guid? studentId,
        Guid createdByUserId,
        string requesterName,
        HelpdeskTicketCategory category,
        GrievancePriority priority,
        string subject,
        string description,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TicketNumber = ticketNumber.Trim().ToUpperInvariant(),
        StudentId = studentId,
        CreatedByUserId = createdByUserId,
        RequesterName = requesterName.Trim(),
        Category = category,
        Priority = priority,
        Subject = subject.Trim(),
        Description = description.Trim(),
        Status = HelpdeskTicketStatus.Open,
        OpenedAtUtc = now
    };

    public HelpdeskTicketComment AddComment(Guid authorUserId, string authorName, string authorRole, bool isInternalNote, string body, DateTimeOffset now)
    {
        var comment = HelpdeskTicketComment.Create(TenantId, Id, authorUserId, authorName, authorRole, isInternalNote, body, now);
        _comments.Add(comment);
        if (!isInternalNote && Status == HelpdeskTicketStatus.Open)
        {
            Status = HelpdeskTicketStatus.InProgress;
        }
        return comment;
    }

    public void UpdateStatus(HelpdeskTicketStatus status, string? assignedToName, string? resolutionSummary, DateTimeOffset now)
    {
        Status = status;
        if (!string.IsNullOrWhiteSpace(assignedToName))
        {
            AssignedToName = assignedToName.Trim();
        }
        if (!string.IsNullOrWhiteSpace(resolutionSummary))
        {
            ResolutionSummary = resolutionSummary.Trim();
        }
        if (status is HelpdeskTicketStatus.Resolved or HelpdeskTicketStatus.Closed)
        {
            ResolvedAtUtc ??= now;
        }
    }
}

public sealed class HelpdeskTicketComment : Entity<Guid>, ITenantEntity
{
    private HelpdeskTicketComment() { }

    public Guid TenantId { get; private set; }
    public Guid TicketId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public string AuthorName { get; private set; } = string.Empty;
    public string AuthorRole { get; private set; } = string.Empty;
    public bool IsInternalNote { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HelpdeskTicketComment Create(
        Guid tenantId,
        Guid ticketId,
        Guid authorUserId,
        string authorName,
        string authorRole,
        bool isInternalNote,
        string body,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TicketId = ticketId,
        AuthorUserId = authorUserId,
        AuthorName = authorName.Trim(),
        AuthorRole = authorRole.Trim(),
        IsInternalNote = isInternalNote,
        Body = body.Trim(),
        CreatedAtUtc = now
    };
}
