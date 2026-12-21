using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Application.Services.Abstractions;
using CollegeERP.Application.Services.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Notifications;
using CollegeERP.Domain.Services;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Services;

internal sealed class StudentServicesService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    INotificationService notificationService,
    ISecurityAuditLogger auditLogger) : IStudentServicesService
{
    public async Task<StudentServicesSummaryDto> GetSummaryAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        var reqQuery = dbContext.StudentServiceRequests.AsNoTracking().Where(r => r.TenantId == tenantId);
        var grievanceQuery = dbContext.StudentGrievances.AsNoTracking().Where(g => g.TenantId == tenantId);
        var ticketQuery = dbContext.HelpdeskTickets.AsNoTracking().Where(t => t.TenantId == tenantId);
        var certQuery = dbContext.VerifiableStudentCertificates.AsNoTracking().Where(c => c.TenantId == tenantId);

        if (!IsServicesStaff())
        {
            var scopedIds = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
            var userId = ParseCurrentUserGuid() ?? Guid.Empty;
            reqQuery = reqQuery.Where(r => scopedIds.Contains(r.StudentId) || r.RequestedByUserId == userId);
            grievanceQuery = grievanceQuery.Where(g => scopedIds.Contains(g.StudentId) || g.SubmittedByUserId == userId);
            ticketQuery = ticketQuery.Where(t => (t.StudentId.HasValue && scopedIds.Contains(t.StudentId.Value)) || t.CreatedByUserId == userId);
            certQuery = certQuery.Where(c => scopedIds.Contains(c.StudentId));
        }

        return new StudentServicesSummaryDto(
            collegeName,
            await reqQuery.CountAsync(cancellationToken),
            await reqQuery.CountAsync(r => r.Status == ServiceRequestStatus.Submitted || r.Status == ServiceRequestStatus.InReview, cancellationToken),
            await reqQuery.CountAsync(r => r.Status == ServiceRequestStatus.Approved || r.Status == ServiceRequestStatus.Completed, cancellationToken),
            await certQuery.CountAsync(c => !c.IsRevoked, cancellationToken),
            await grievanceQuery.CountAsync(g => g.Status != GrievanceStatus.Resolved && g.Status != GrievanceStatus.Closed, cancellationToken),
            await ticketQuery.CountAsync(t => t.Status != HelpdeskTicketStatus.Resolved && t.Status != HelpdeskTicketStatus.Closed, cancellationToken));
    }

    public async Task<IReadOnlyList<ServiceApprovalChainDto>> GetApprovalChainsAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var chains = await dbContext.ServiceApprovalChains.AsNoTracking()
            .Include(c => c.Steps)
            .Where(c => c.TenantId == tenantId)
            .OrderBy(c => c.ServiceType)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return chains.Select(MapChainDto).ToList();
    }

    public async Task<ServiceApprovalChainDto> UpsertApprovalChainAsync(
        UpsertServiceApprovalChainRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var normCode = request.Code.Trim().ToUpperInvariant();
        if (request.IsDefault)
        {
            var existingDefaults = await dbContext.ServiceApprovalChains
                .Where(c => c.TenantId == tenantId && c.ServiceType == request.ServiceType && c.IsDefault && c.Code != normCode)
                .ToListAsync(cancellationToken);
            foreach (var d in existingDefaults)
            {
                d.UpdateMetadata(d.Name, d.Description, false, d.IsActive);
            }
        }

        var chain = await dbContext.ServiceApprovalChains
            .Include(c => c.Steps)
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Code == normCode, cancellationToken);

        if (chain is null)
        {
            chain = ServiceApprovalChain.Create(tenantId, normCode, request.Name, request.ServiceType, request.Description, request.IsDefault, request.IsActive);
            foreach (var s in request.Steps.OrderBy(x => x.StepOrder))
            {
                chain.AddStep(s.StepOrder, s.StepName, s.ApproverRole, s.DepartmentLabel, s.SlaHours, s.IsMandatory);
            }
            dbContext.ServiceApprovalChains.Add(chain);
        }
        else
        {
            if (chain.Steps.Count > 0)
            {
                dbContext.ServiceApprovalChainSteps.RemoveRange(chain.Steps);
                chain.ClearSteps();
            }
            chain.UpdateMetadata(request.Name, request.Description, request.IsDefault, request.IsActive);
            foreach (var s in request.Steps.OrderBy(x => x.StepOrder))
            {
                var step = chain.AddStep(s.StepOrder, s.StepName, s.ApproverRole, s.DepartmentLabel, s.SlaHours, s.IsMandatory);
                dbContext.ServiceApprovalChainSteps.Add(step);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("services.approval_chain_saved", nameof(ServiceApprovalChain), chain.Id.ToString(),
            new { chain.Code, chain.ServiceType, StepsCount = chain.Steps.Count }, tenantId, cancellationToken: cancellationToken);

        return MapChainDto(chain);
    }

    public async Task<IReadOnlyList<StudentServiceRequestDto>> GetServiceRequestsAsync(
        Guid? collegeId,
        Guid? studentId,
        StudentServiceType? serviceType,
        ServiceRequestStatus? status,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentServiceRequests.AsNoTracking()
            .Include(r => r.ApprovalSteps)
            .Where(r => r.TenantId == tenantId);

        if (!IsServicesStaff())
        {
            var scopedIds = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
            var userId = ParseCurrentUserGuid() ?? Guid.Empty;
            query = query.Where(r => scopedIds.Contains(r.StudentId) || r.RequestedByUserId == userId);
        }

        if (studentId.HasValue) query = query.Where(r => r.StudentId == studentId.Value);
        if (serviceType.HasValue) query = query.Where(r => r.ServiceType == serviceType.Value);
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);

        var rows = await query.OrderByDescending(r => r.SubmittedAtUtc).Take(200).ToListAsync(cancellationToken);
        return await MapServiceRequestDtosAsync(tenantId, rows, cancellationToken);
    }

    public async Task<StudentServiceRequestDto> SubmitServiceRequestAsync(
        CreateStudentServiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await ResolveTargetStudentForActionAsync(tenantId, request.StudentId, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        ServiceApprovalChain? chain = null;
        if (request.ApprovalChainId.HasValue)
        {
            chain = await dbContext.ServiceApprovalChains
                .Include(c => c.Steps)
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == request.ApprovalChainId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(ServiceApprovalChain), request.ApprovalChainId.Value);
        }
        else
        {
            chain = await dbContext.ServiceApprovalChains
                .Include(c => c.Steps)
                .Where(c => c.TenantId == tenantId && c.ServiceType == request.ServiceType && c.IsActive)
                .OrderByDescending(c => c.IsDefault)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (chain is null)
        {
            chain = CreateDefaultChainForServiceType(tenantId, request.ServiceType);
            dbContext.ServiceApprovalChains.Add(chain);
        }

        var orderedSteps = chain.Steps.OrderBy(s => s.StepOrder).ToList();
        var reqNumber = $"SRV-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var actorUserId = ParseCurrentUserGuid() ?? student.UserId ?? Guid.NewGuid();
        var actorName = currentUserService.Email ?? student.FullName;

        var entity = StudentServiceRequest.Create(
            tenantId, reqNumber, student.Id, actorUserId, actorName,
            request.ServiceType, chain.Id, request.Purpose, request.AdditionalDetails,
            request.TargetInstitutionName, request.DocumentReferenceName, request.DocumentReferenceUrl,
            orderedSteps.Count, now);

        foreach (var s in orderedSteps)
        {
            entity.AddApprovalStep(s.StepOrder, s.StepName, s.ApproverRole, s.DepartmentLabel);
        }

        var submitAudit = ServiceApprovalAuditLog.Create(
            tenantId, entity.Id, entity.RequestNumber, 0, "Submission",
            "RequestSubmitted", actorUserId, actorName,
            IsServicesStaff() ? "Staff" : "Student/Parent",
            ServiceRequestStatus.Submitted, entity.Status, request.Purpose, now);

        dbContext.StudentServiceRequests.Add(entity);
        dbContext.ServiceApprovalAuditLogs.Add(submitAudit);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("services.request_submitted", nameof(StudentServiceRequest), entity.Id.ToString(),
            new { entity.RequestNumber, entity.ServiceType, chain.Code }, tenantId, cancellationToken: cancellationToken);

        await notificationService.DispatchAsync(new DispatchNotificationRequest(
            tenantId, $"SRV-SUB-{entity.Id:N}", NotificationEventType.CollegeAnnouncement,
            NotificationChannel.InApp, NotificationPriority.Normal,
            student.UserId, student.Email, student.FullName,
            null, $"Service Request Submitted ({entity.RequestNumber})",
            $"Your {entity.ServiceType} request is now in review across {entity.TotalSteps} approval stage(s).",
            "/services/student-services", null, null, true), cancellationToken);

        return (await MapServiceRequestDtosAsync(tenantId, [entity], cancellationToken))[0];
    }

    public async Task<StudentServiceRequestDto> DecideApprovalStepAsync(
        Guid requestId,
        DecideServiceRequestStepCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentServiceRequests
            .Include(r => r.ApprovalSteps)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == requestId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentServiceRequest), requestId);

        var now = dateTimeProvider.UtcNow;
        var actorUserId = ParseCurrentUserGuid() ?? Guid.Empty;
        var actorEmail = currentUserService.Email ?? "Approver";
        var actorRole = ResolveActorRoleLabel();

        ServiceApprovalAuditLog auditEntry;
        try
        {
            auditEntry = entity.RecordStepDecision(
                command.StepOrder, command.Decision, actorUserId, actorEmail, actorRole, command.Remarks, now);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        dbContext.ServiceApprovalAuditLogs.Add(auditEntry);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("services.step_decided", nameof(StudentServiceRequest), entity.Id.ToString(),
            new { entity.RequestNumber, command.StepOrder, command.Decision, entity.Status }, tenantId, cancellationToken: cancellationToken);

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == entity.StudentId, cancellationToken);

        if (student is not null)
        {
            await notificationService.DispatchAsync(new DispatchNotificationRequest(
                tenantId, $"SRV-STEP-{entity.Id:N}-{command.StepOrder}-{command.Decision}", NotificationEventType.CollegeAnnouncement,
                NotificationChannel.InApp, NotificationPriority.Normal,
                student.UserId, student.Email, student.FullName,
                null, $"Service Request Update ({entity.RequestNumber})",
                $"Stage #{command.StepOrder} recorded '{command.Decision}'. Current status: {entity.Status}.",
                "/services/student-services", null, null, true), cancellationToken);
        }

        return (await MapServiceRequestDtosAsync(tenantId, [entity], cancellationToken))[0];
    }

    public async Task<StudentServiceRequestDto> VerifyDocumentAsync(
        Guid requestId,
        VerifyServiceDocumentCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentServiceRequests
            .Include(r => r.ApprovalSteps)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == requestId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentServiceRequest), requestId);

        var prevStatus = entity.Status;
        var now = dateTimeProvider.UtcNow;
        var actorEmail = currentUserService.Email ?? "Verifier";
        var actorRole = ResolveActorRoleLabel();

        entity.MarkDocumentVerified(command.IsVerified, command.VerificationNotes, actorEmail, now);

        var audit = ServiceApprovalAuditLog.Create(
            tenantId, entity.Id, entity.RequestNumber, entity.CurrentStepOrder, "Document Verification",
            command.IsVerified ? "DocumentVerified" : "DocumentRejected",
            ParseCurrentUserGuid() ?? Guid.Empty, actorEmail, actorRole,
            prevStatus, entity.Status, command.VerificationNotes, now);

        dbContext.ServiceApprovalAuditLogs.Add(audit);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("services.document_verified", nameof(StudentServiceRequest), entity.Id.ToString(),
            new { entity.RequestNumber, command.IsVerified }, tenantId, cancellationToken: cancellationToken);

        return (await MapServiceRequestDtosAsync(tenantId, [entity], cancellationToken))[0];
    }

    public async Task<VerifiableCertificateDto> IssueCertificateAsync(
        Guid requestId,
        IssueVerifiableCertificateCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.StudentServiceRequests
            .Include(r => r.ApprovalSteps)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == requestId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentServiceRequest), requestId);

        if (entity.Status is not (ServiceRequestStatus.Approved or ServiceRequestStatus.Completed))
        {
            throw new ConflictException($"Service request '{entity.RequestNumber}' must be Approved before issuing a certificate.");
        }

        if (entity.IssuedCertificateId.HasValue)
        {
            var existingCert = await dbContext.VerifiableStudentCertificates.AsNoTracking()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == entity.IssuedCertificateId.Value, cancellationToken);
            if (existingCert is not null)
            {
                return MapCertificateDto(existingCert);
            }
        }

        var student = await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == entity.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), entity.StudentId);

        var courseName = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Id == student.CourseId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Academic Program";

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        var now = dateTimeProvider.UtcNow;
        var certNo = $"CERT-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var verificationCode = $"QR-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
        var qrUrl = $"/verify-certificate/{verificationCode}";
        var summary = string.IsNullOrWhiteSpace(command.SummaryText)
            ? $"Official {entity.ServiceType} issued for {student.FullName} ({student.StudentIdNumber}) enrolled in {courseName} at {collegeName}. Purpose: {entity.Purpose}."
            : command.SummaryText.Trim();

        var actorEmail = currentUserService.Email ?? "Registrar";
        var cert = VerifiableStudentCertificate.Issue(
            tenantId, entity.Id, student.Id, entity.ServiceType, certNo, verificationCode, qrUrl,
            student.FullName, student.StudentIdNumber, courseName, collegeName, summary, actorEmail, now, command.ExpiresAtUtc);

        var prevStatus = entity.Status;
        entity.AttachIssuedCertificate(cert.Id, now);

        var audit = ServiceApprovalAuditLog.Create(
            tenantId, entity.Id, entity.RequestNumber, entity.TotalSteps, "Certificate Issuance",
            "CertificateIssued", ParseCurrentUserGuid() ?? Guid.Empty, actorEmail,
            ResolveActorRoleLabel(),
            prevStatus, entity.Status, $"Issued certificate {cert.CertificateNumber} (QR {cert.VerificationCode})", now);

        dbContext.VerifiableStudentCertificates.Add(cert);
        dbContext.ServiceApprovalAuditLogs.Add(audit);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("services.certificate_issued", nameof(VerifiableStudentCertificate), cert.Id.ToString(),
            new { cert.CertificateNumber, cert.VerificationCode, student.StudentIdNumber }, tenantId, cancellationToken: cancellationToken);

        await notificationService.DispatchAsync(new DispatchNotificationRequest(
            tenantId, $"CERT-ISSUED-{cert.Id:N}", NotificationEventType.CollegeAnnouncement,
            NotificationChannel.InApp, NotificationPriority.High,
            student.UserId, student.Email, student.FullName,
            null, $"Certificate Issued: {cert.CertificateNumber}",
            $"Your {cert.CertificateType} ({cert.CertificateNumber}) is ready with QR verification code {cert.VerificationCode}.",
            qrUrl, null, null, true), cancellationToken);

        return MapCertificateDto(cert);
    }

    public async Task<IReadOnlyList<VerifiableCertificateDto>> GetCertificatesAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.VerifiableStudentCertificates.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (!IsServicesStaff())
        {
            var scopedIds = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
            query = query.Where(c => scopedIds.Contains(c.StudentId));
        }

        if (studentId.HasValue) query = query.Where(c => c.StudentId == studentId.Value);

        var rows = await query.OrderByDescending(c => c.IssuedAtUtc).Take(200).ToListAsync(cancellationToken);
        return rows.Select(MapCertificateDto).ToList();
    }

    public async Task<VerifiableCertificateDto> RevokeCertificateAsync(
        Guid certificateId,
        RevokeCertificateCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(command.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cert = await dbContext.VerifiableStudentCertificates
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == certificateId, cancellationToken)
            ?? throw new NotFoundException(nameof(VerifiableStudentCertificate), certificateId);

        cert.Revoke(command.Reason, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("services.certificate_revoked", nameof(VerifiableStudentCertificate), cert.Id.ToString(),
            new { cert.CertificateNumber, command.Reason }, tenantId, cancellationToken: cancellationToken);

        return MapCertificateDto(cert);
    }

    public async Task<PublicCertificateVerificationDto> VerifyCertificateByCodeAsync(
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        var code = verificationCode.Trim().ToUpperInvariant();
        var cert = await dbContext.VerifiableStudentCertificates.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.VerificationCode == code, cancellationToken);

        if (cert is null)
        {
            return new PublicCertificateVerificationDto(
                false, false, "NotFound",
                "No certificate matches the provided QR verification code.",
                null, code, null, null, null, null, null, null, null, null, null, false, null, null);
        }

        var expired = cert.ExpiresAtUtc.HasValue && cert.ExpiresAtUtc.Value < dateTimeProvider.UtcNow;
        var intact = cert.VerifyIntegrity();
        var isValid = intact && !expired;
        var statusLabel = cert.IsRevoked
            ? "Revoked"
            : expired
                ? "Expired"
                : intact
                    ? "Verified"
                    : "Tampered";

        var message = cert.IsRevoked
            ? $"Certificate was revoked: {cert.RevocationReason ?? "Official revocation"}."
            : expired
                ? "Certificate validity period has expired."
                : intact
                    ? "Certificate authenticity and SHA-256 cryptographic signature verified."
                    : "Certificate signature mismatch detected.";

        return new PublicCertificateVerificationDto(
            true, isValid, statusLabel, message,
            cert.CertificateNumber, cert.VerificationCode, cert.CertificateType,
            cert.StudentFullName, cert.StudentIdNumber, cert.CourseName, cert.CollegeName,
            cert.SummaryText, cert.IssuedBy, cert.IssuedAtUtc, cert.ExpiresAtUtc,
            cert.IsRevoked, cert.RevocationReason, cert.DigitalSignatureHash);
    }

    public async Task<IReadOnlyList<ServiceApprovalAuditLogDto>> GetApprovalAuditLogsAsync(
        Guid? collegeId,
        Guid? serviceRequestId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.ServiceApprovalAuditLogs.AsNoTracking().Where(l => l.TenantId == tenantId);
        if (!IsServicesStaff())
        {
            var scopedIds = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
            var reqIds = await dbContext.StudentServiceRequests.AsNoTracking()
                .Where(r => r.TenantId == tenantId && scopedIds.Contains(r.StudentId))
                .Select(r => r.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(l => reqIds.Contains(l.ServiceRequestId));
        }

        if (serviceRequestId.HasValue)
        {
            query = query.Where(l => l.ServiceRequestId == serviceRequestId.Value);
        }

        var rows = await query.OrderByDescending(l => l.OccurredAtUtc).Take(300).ToListAsync(cancellationToken);
        return rows.Select(l => new ServiceApprovalAuditLogDto(
            l.Id, l.ServiceRequestId, l.RequestNumber, l.StepOrder, l.StepName, l.Action,
            l.ActorEmail, l.ActorRole, l.PreviousStatus, l.NewStatus, l.Remarks, l.OccurredAtUtc)).ToList();
    }

    public async Task<IReadOnlyList<StudentGrievanceDto>> GetGrievancesAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.StudentGrievances.AsNoTracking().Where(g => g.TenantId == tenantId);
        if (!IsServicesStaff())
        {
            var scopedIds = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
            var userId = ParseCurrentUserGuid() ?? Guid.Empty;
            query = query.Where(g => scopedIds.Contains(g.StudentId) || g.SubmittedByUserId == userId);
        }

        if (studentId.HasValue) query = query.Where(g => g.StudentId == studentId.Value);

        var rows = await query.OrderByDescending(g => g.SubmittedAtUtc).Take(200).ToListAsync(cancellationToken);
        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToDictionaryAsync(s => s.Id, s => s.FirstName + " " + s.LastName, cancellationToken);

        return rows.Select(g => new StudentGrievanceDto(
            g.Id, g.GrievanceNumber, g.StudentId,
            g.IsAnonymous ? "Anonymous Student" : students.GetValueOrDefault(g.StudentId, "Student"),
            g.IsAnonymous, g.Category, g.Priority, g.Subject, g.Description,
            g.Status, g.AssignedToName, g.EscalationLevel, g.ResolutionNotes, g.ResolvedBy,
            g.SubmittedAtUtc, g.ResolvedAtUtc)).ToList();
    }

    public async Task<StudentGrievanceDto> SubmitGrievanceAsync(
        CreateGrievanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await ResolveTargetStudentForActionAsync(tenantId, request.StudentId, cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var number = $"GRV-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var g = StudentGrievance.Create(
            tenantId, number, student.Id, ParseCurrentUserGuid() ?? student.UserId ?? Guid.NewGuid(),
            request.IsAnonymous, request.Category, request.Priority, request.Subject, request.Description, now);

        dbContext.StudentGrievances.Add(g);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("services.grievance_submitted", nameof(StudentGrievance), g.Id.ToString(),
            new { g.GrievanceNumber, g.Category, g.Priority, g.IsAnonymous }, tenantId, cancellationToken: cancellationToken);

        return new StudentGrievanceDto(
            g.Id, g.GrievanceNumber, g.StudentId, g.IsAnonymous ? "Anonymous Student" : student.FullName,
            g.IsAnonymous, g.Category, g.Priority, g.Subject, g.Description,
            g.Status, g.AssignedToName, g.EscalationLevel, g.ResolutionNotes, g.ResolvedBy,
            g.SubmittedAtUtc, g.ResolvedAtUtc);
    }

    public async Task<StudentGrievanceDto> UpdateGrievanceAsync(
        Guid grievanceId,
        UpdateGrievanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var g = await dbContext.StudentGrievances
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == grievanceId, cancellationToken)
            ?? throw new NotFoundException(nameof(StudentGrievance), grievanceId);

        var actor = currentUserService.Email ?? "GrievanceOfficer";
        g.UpdateStatus(request.Status, request.AssignedToName, request.Escalate, request.ResolutionNotes, actor, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("services.grievance_updated", nameof(StudentGrievance), g.Id.ToString(),
            new { g.GrievanceNumber, g.Status, g.EscalationLevel }, tenantId, cancellationToken: cancellationToken);

        var studentName = g.IsAnonymous
            ? "Anonymous Student"
            : await dbContext.Students.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Id == g.StudentId)
                .Select(s => s.FirstName + " " + s.LastName)
                .FirstOrDefaultAsync(cancellationToken) ?? "Student";

        return new StudentGrievanceDto(
            g.Id, g.GrievanceNumber, g.StudentId, studentName,
            g.IsAnonymous, g.Category, g.Priority, g.Subject, g.Description,
            g.Status, g.AssignedToName, g.EscalationLevel, g.ResolutionNotes, g.ResolvedBy,
            g.SubmittedAtUtc, g.ResolvedAtUtc);
    }

    public async Task<IReadOnlyList<HelpdeskTicketDto>> GetTicketsAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HelpdeskTickets.AsNoTracking()
            .Include(t => t.Comments)
            .Where(t => t.TenantId == tenantId);

        if (!IsServicesStaff())
        {
            var scopedIds = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
            var userId = ParseCurrentUserGuid() ?? Guid.Empty;
            query = query.Where(t => (t.StudentId.HasValue && scopedIds.Contains(t.StudentId.Value)) || t.CreatedByUserId == userId);
        }

        if (studentId.HasValue) query = query.Where(t => t.StudentId == studentId.Value);

        var rows = await query.OrderByDescending(t => t.OpenedAtUtc).Take(200).ToListAsync(cancellationToken);
        var hideInternal = !IsServicesStaff();
        return rows.Select(t => MapTicketDto(t, hideInternal)).ToList();
    }

    public async Task<HelpdeskTicketDto> CreateTicketAsync(
        CreateHelpdeskTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        Guid? targetStudentId = null;
        string requesterName = currentUserService.Email ?? "Campus User";

        if (request.StudentId.HasValue || !IsServicesStaff())
        {
            var student = await ResolveTargetStudentForActionAsync(tenantId, request.StudentId, cancellationToken);
            targetStudentId = student.Id;
            requesterName = currentUserService.Email ?? student.FullName;
        }

        var now = dateTimeProvider.UtcNow;
        var ticketNo = $"TKT-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var ticket = HelpdeskTicket.Create(
            tenantId, ticketNo, targetStudentId, ParseCurrentUserGuid() ?? Guid.NewGuid(),
            requesterName, request.Category, request.Priority, request.Subject, request.Description, now);

        dbContext.HelpdeskTickets.Add(ticket);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapTicketDto(ticket, hideInternalNotes: !IsServicesStaff());
    }

    public async Task<HelpdeskTicketDto> AddTicketCommentAsync(
        Guid ticketId,
        AddHelpdeskCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var ticket = await dbContext.HelpdeskTickets
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException(nameof(HelpdeskTicket), ticketId);

        if (!IsServicesStaff())
        {
            var scopedIds = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
            var userId = ParseCurrentUserGuid() ?? Guid.Empty;
            if (ticket.CreatedByUserId != userId && (!ticket.StudentId.HasValue || !scopedIds.Contains(ticket.StudentId.Value)))
            {
                throw new ForbiddenAccessException("Access denied for this helpdesk ticket.");
            }
        }

        var isInternal = request.IsInternalNote && IsServicesStaff();
        var comment = ticket.AddComment(
            ParseCurrentUserGuid() ?? Guid.Empty,
            currentUserService.Email ?? "User",
            ResolveActorRoleLabel(),
            isInternal,
            request.Body,
            dateTimeProvider.UtcNow);

        dbContext.HelpdeskTicketComments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapTicketDto(ticket, hideInternalNotes: !IsServicesStaff());
    }

    public async Task<HelpdeskTicketDto> UpdateTicketStatusAsync(
        Guid ticketId,
        UpdateHelpdeskTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var ticket = await dbContext.HelpdeskTickets
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException(nameof(HelpdeskTicket), ticketId);

        ticket.UpdateStatus(request.Status, request.AssignedToName, request.ResolutionSummary, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapTicketDto(ticket, hideInternalNotes: false);
    }

    private Guid? ParseCurrentUserGuid() =>
        Guid.TryParse(currentUserService.UserId, out var parsed) ? parsed : null;

    private string ResolveActorRoleLabel() =>
        currentUserService.HasPermission(Permissions.StudentServices.Manage)
            ? "CollegeAdmin"
            : currentUserService.HasPermission(Permissions.StudentServices.Approve)
                ? "Approver"
                : currentUserService.HasPermission(Permissions.ParentPortal.Portal)
                    ? "Parent"
                    : "Student";

    private bool IsServicesStaff() =>
        currentUserService.HasPermission(Permissions.StudentServices.Read) ||
        currentUserService.HasPermission(Permissions.StudentServices.Manage) ||
        currentUserService.HasPermission(Permissions.StudentServices.Approve);

    private async Task<HashSet<Guid>> ResolveOwnOrWardStudentIdsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var userId = ParseCurrentUserGuid();
        var email = currentUserService.Email?.Trim().ToLowerInvariant();
        var ids = new HashSet<Guid>();

        var directStudents = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId &&
                        ((userId != null && s.UserId == userId) || (email != null && s.Email.ToLower() == email)))
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);
        foreach (var id in directStudents) ids.Add(id);

        var parentLinks = await dbContext.ParentStudentLinks.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.IsActive &&
                        ((userId != null && l.ParentUserId == userId) || (email != null && l.ParentEmail == email)))
            .Select(l => l.StudentId)
            .ToListAsync(cancellationToken);
        foreach (var id in parentLinks) ids.Add(id);

        if (email != null)
        {
            var guardianIds = await dbContext.StudentGuardians.AsNoTracking()
                .Where(g => g.TenantId == tenantId && g.Email != null && g.Email.ToLower() == email)
                .Select(g => g.StudentId)
                .ToListAsync(cancellationToken);
            foreach (var id in guardianIds) ids.Add(id);
        }

        return ids;
    }

    private async Task<Student> ResolveTargetStudentForActionAsync(Guid tenantId, Guid? requestedStudentId, CancellationToken cancellationToken)
    {
        if (IsServicesStaff())
        {
            var target = requestedStudentId.HasValue
                ? await dbContext.Students.AsNoTracking()
                    .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == requestedStudentId.Value, cancellationToken)
                : await dbContext.Students.AsNoTracking()
                    .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

            return target ?? throw new NotFoundException(nameof(Student), requestedStudentId ?? Guid.Empty);
        }

        var allowed = await ResolveOwnOrWardStudentIdsAsync(tenantId, cancellationToken);
        if (allowed.Count == 0)
        {
            throw new ForbiddenAccessException("Your account is not linked to an enrolled student profile.");
        }

        var chosenId = requestedStudentId ?? allowed.First();
        if (!allowed.Contains(chosenId))
        {
            throw new ForbiddenAccessException("You can only submit service requests or grievances for your own linked student record.");
        }

        return await dbContext.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == chosenId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), chosenId);
    }

    private async Task<List<StudentServiceRequestDto>> MapServiceRequestDtosAsync(
        Guid tenantId,
        IReadOnlyList<StudentServiceRequest> rows,
        CancellationToken cancellationToken)
    {
        var students = await dbContext.Students.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var chains = await dbContext.ServiceApprovalChains.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        return rows.Select(r =>
        {
            students.TryGetValue(r.StudentId, out var stu);
            return new StudentServiceRequestDto(
                r.Id,
                r.RequestNumber,
                r.StudentId,
                stu?.FullName ?? r.RequestedByName,
                stu?.StudentIdNumber ?? "N/A",
                r.ServiceType,
                r.ApprovalChainId,
                chains.GetValueOrDefault(r.ApprovalChainId, "Standard Approval Chain"),
                r.Purpose,
                r.AdditionalDetails,
                r.TargetInstitutionName,
                r.DocumentReferenceName,
                r.DocumentReferenceUrl,
                r.Status,
                r.CurrentStepOrder,
                r.TotalSteps,
                r.SubmittedAtUtc,
                r.CompletedAtUtc,
                r.IssuedCertificateId,
                r.VerificationStatus,
                r.VerificationNotes,
                r.VerifiedBy,
                r.VerifiedAtUtc,
                r.ApprovalSteps.OrderBy(s => s.StepOrder)
                    .Select(s => new ServiceRequestApprovalStepDto(
                        s.Id, s.StepOrder, s.StepName, s.RequiredRole, s.DepartmentLabel,
                        s.Decision, s.DecidedByName, s.DecidedByRole, s.Remarks, s.DecidedAtUtc))
                    .ToList());
        }).ToList();
    }

    private static ServiceApprovalChain CreateDefaultChainForServiceType(Guid tenantId, StudentServiceType type)
    {
        var code = $"DEFAULT_{type.ToString().ToUpperInvariant()}";
        var chain = ServiceApprovalChain.Create(
            tenantId,
            code,
            $"Default {type} Workflow",
            type,
            "Auto-provisioned multi-stage departmental approval workflow.",
            isDefault: true);

        switch (type)
        {
            case StudentServiceType.TransferCertificate:
            case StudentServiceType.NoDuesClearance:
                chain.AddStep(1, "Library & Lab No-Dues", "Librarian", "Library & Laboratories", 24);
                chain.AddStep(2, "Accounts & Fee Clearance", "Accountant", "Finance & Accounts", 24);
                chain.AddStep(3, "Registrar & Principal Approval", "Principal", "Academic Registrar", 48);
                break;

            case StudentServiceType.MigrationCertificate:
                chain.AddStep(1, "Academic Record Verification", "HOD", "Department Office", 24);
                chain.AddStep(2, "Registrar Sign-off", "CollegeAdmin", "Registrar Office", 48);
                break;

            default:
                chain.AddStep(1, "Document & Eligibility Check", "Faculty", "Student Affairs", 24);
                chain.AddStep(2, "Registrar Approval", "CollegeAdmin", "Registrar Office", 24);
                break;
        }

        return chain;
    }

    private static ServiceApprovalChainDto MapChainDto(ServiceApprovalChain c) =>
        new(
            c.Id, c.Code, c.Name, c.ServiceType, c.Description, c.IsDefault, c.IsActive,
            c.Steps.OrderBy(s => s.StepOrder)
                .Select(s => new ServiceApprovalChainStepDto(s.Id, s.StepOrder, s.StepName, s.ApproverRole, s.DepartmentLabel, s.SlaHours, s.IsMandatory))
                .ToList());

    private static VerifiableCertificateDto MapCertificateDto(VerifiableStudentCertificate c) =>
        new(
            c.Id, c.ServiceRequestId, c.StudentId, c.CertificateType,
            c.CertificateNumber, c.VerificationCode, c.QrPayloadUrl, c.DigitalSignatureHash,
            c.StudentFullName, c.StudentIdNumber, c.CourseName, c.CollegeName, c.SummaryText,
            c.IssuedBy, c.IssuedAtUtc, c.ExpiresAtUtc, c.IsRevoked, c.RevocationReason, c.RevokedAtUtc,
            c.VerifyIntegrity());

    private static HelpdeskTicketDto MapTicketDto(HelpdeskTicket t, bool hideInternalNotes) =>
        new(
            t.Id, t.TicketNumber, t.StudentId, t.RequesterName, t.Category, t.Priority,
            t.Subject, t.Description, t.Status, t.AssignedToName, t.ResolutionSummary,
            t.OpenedAtUtc, t.ResolvedAtUtc,
            t.Comments.Where(c => !hideInternalNotes || !c.IsInternalNote)
                .OrderBy(c => c.CreatedAtUtc)
                .Select(c => new HelpdeskTicketCommentDto(c.Id, c.AuthorName, c.AuthorRole, c.IsInternalNote, c.Body, c.CreatedAtUtc))
                .ToList());
}
