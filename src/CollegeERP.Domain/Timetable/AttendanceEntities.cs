using CollegeERP.Domain.Common;
using CollegeERP.Domain.Faculty;

namespace CollegeERP.Domain.Timetable;

public sealed class AttendanceRuleConfig : AuditableEntity<Guid>, ITenantEntity
{
    private AttendanceRuleConfig() { }

    public Guid TenantId { get; private set; }
    public Guid? CourseId { get; private set; }
    public string RuleName { get; private set; } = string.Empty;
    public decimal MinimumAttendancePercentage { get; private set; } = 75m;
    public decimal WarningThresholdPercentage { get; private set; } = 80m;
    public decimal CriticalThresholdPercentage { get; private set; } = 65m;
    public int LateGraceMinutes { get; private set; } = 10;
    public decimal LateCountWeight { get; private set; } = 1.0m;
    public int LateToAbsentConversionCount { get; private set; } = 0;
    public bool RequireSessionApproval { get; private set; }
    public bool AllowQrCheckIn { get; private set; } = true;
    public int QrTokenExpiryMinutes { get; private set; } = 10;
    public bool AutoNotifyParentsOnAbsence { get; private set; } = true;
    public bool AutoNotifyParentsOnShortage { get; private set; } = true;
    public int CorrectionWindowDays { get; private set; } = 7;
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AttendanceRuleConfig Create(
        Guid tenantId,
        Guid? courseId,
        string ruleName,
        decimal minimumAttendancePercentage,
        decimal warningThresholdPercentage,
        decimal criticalThresholdPercentage,
        int lateGraceMinutes,
        decimal lateCountWeight,
        int lateToAbsentConversionCount,
        bool requireSessionApproval,
        bool allowQrCheckIn,
        int qrTokenExpiryMinutes,
        bool autoNotifyParentsOnAbsence,
        bool autoNotifyParentsOnShortage,
        int correctionWindowDays,
        bool isDefault,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CourseId = courseId,
        RuleName = ruleName.Trim(),
        MinimumAttendancePercentage = Math.Clamp(minimumAttendancePercentage, 1m, 100m),
        WarningThresholdPercentage = Math.Clamp(warningThresholdPercentage, 1m, 100m),
        CriticalThresholdPercentage = Math.Clamp(criticalThresholdPercentage, 0m, 100m),
        LateGraceMinutes = Math.Clamp(lateGraceMinutes, 0, 120),
        LateCountWeight = Math.Clamp(lateCountWeight, 0m, 1m),
        LateToAbsentConversionCount = Math.Clamp(lateToAbsentConversionCount, 0, 20),
        RequireSessionApproval = requireSessionApproval,
        AllowQrCheckIn = allowQrCheckIn,
        QrTokenExpiryMinutes = Math.Clamp(qrTokenExpiryMinutes, 1, 180),
        AutoNotifyParentsOnAbsence = autoNotifyParentsOnAbsence,
        AutoNotifyParentsOnShortage = autoNotifyParentsOnShortage,
        CorrectionWindowDays = Math.Clamp(correctionWindowDays, 1, 90),
        IsDefault = isDefault,
        IsActive = isActive
    };

    public void Update(
        string ruleName,
        decimal minimumAttendancePercentage,
        decimal warningThresholdPercentage,
        decimal criticalThresholdPercentage,
        int lateGraceMinutes,
        decimal lateCountWeight,
        int lateToAbsentConversionCount,
        bool requireSessionApproval,
        bool allowQrCheckIn,
        int qrTokenExpiryMinutes,
        bool autoNotifyParentsOnAbsence,
        bool autoNotifyParentsOnShortage,
        int correctionWindowDays,
        bool isDefault,
        bool isActive)
    {
        RuleName = ruleName.Trim();
        MinimumAttendancePercentage = Math.Clamp(minimumAttendancePercentage, 1m, 100m);
        WarningThresholdPercentage = Math.Clamp(warningThresholdPercentage, 1m, 100m);
        CriticalThresholdPercentage = Math.Clamp(criticalThresholdPercentage, 0m, 100m);
        LateGraceMinutes = Math.Clamp(lateGraceMinutes, 0, 120);
        LateCountWeight = Math.Clamp(lateCountWeight, 0m, 1m);
        LateToAbsentConversionCount = Math.Clamp(lateToAbsentConversionCount, 0, 20);
        RequireSessionApproval = requireSessionApproval;
        AllowQrCheckIn = allowQrCheckIn;
        QrTokenExpiryMinutes = Math.Clamp(qrTokenExpiryMinutes, 1, 180);
        AutoNotifyParentsOnAbsence = autoNotifyParentsOnAbsence;
        AutoNotifyParentsOnShortage = autoNotifyParentsOnShortage;
        CorrectionWindowDays = Math.Clamp(correctionWindowDays, 1, 90);
        IsDefault = isDefault;
        IsActive = isActive;
    }

    public decimal CalculateEffectiveAttendancePercentage(int presentCount, int excusedCount, int lateCount, int absentCount)
    {
        var total = presentCount + excusedCount + lateCount + absentCount;
        if (total <= 0)
        {
            return 100m;
        }

        var convertedLateAbsences = LateToAbsentConversionCount > 0 ? lateCount / LateToAbsentConversionCount : 0;
        var creditedLates = Math.Max(0, lateCount - convertedLateAbsences) * LateCountWeight;
        var effectivePresent = presentCount + excusedCount + creditedLates;
        return Math.Round(Math.Clamp(effectivePresent / total * 100m, 0m, 100m), 2);
    }
}

public sealed class AttendanceRegisterSession : AuditableEntity<Guid>, ITenantEntity
{
    private AttendanceRegisterSession() { }

    public Guid TenantId { get; private set; }
    public Guid? TimetableEntryId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid SemesterId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? SectionId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid? ClassroomId { get; private set; }
    public DateOnly SessionDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string TopicCovered { get; private set; } = string.Empty;
    public AttendanceCaptureMethod CaptureMethod { get; private set; } = AttendanceCaptureMethod.Manual;
    public AttendanceSessionApprovalStatus ApprovalStatus { get; private set; } = AttendanceSessionApprovalStatus.Approved;
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public string? ApprovalNotes { get; private set; }
    public string? QrCodeToken { get; private set; }
    public string? QrTokenHash { get; private set; }
    public DateTimeOffset? QrExpiresAtUtc { get; private set; }
    public bool IsQrActive { get; private set; }
    public int PresentCount { get; private set; }
    public int AbsentCount { get; private set; }
    public int LateCount { get; private set; }
    public int ExcusedCount { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AttendanceRegisterSession Create(
        Guid tenantId,
        Guid? timetableEntryId,
        Guid academicYearId,
        Guid semesterId,
        Guid courseId,
        Guid? branchId,
        Guid? sectionId,
        Guid subjectId,
        Guid facultyMemberId,
        Guid? classroomId,
        DateOnly sessionDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string topicCovered,
        AttendanceCaptureMethod captureMethod,
        bool requireApproval,
        string markedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TimetableEntryId = timetableEntryId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        CourseId = courseId,
        BranchId = branchId,
        SectionId = sectionId,
        SubjectId = subjectId,
        FacultyMemberId = facultyMemberId,
        ClassroomId = classroomId,
        SessionDate = sessionDate,
        StartTime = startTime,
        EndTime = endTime,
        TopicCovered = string.IsNullOrWhiteSpace(topicCovered) ? "Scheduled Class Session" : topicCovered.Trim(),
        CaptureMethod = captureMethod,
        ApprovalStatus = requireApproval ? AttendanceSessionApprovalStatus.PendingApproval : AttendanceSessionApprovalStatus.Approved,
        ApprovedBy = requireApproval ? null : markedBy.Trim(),
        ApprovedAtUtc = requireApproval ? null : now
    };

    public void UpdateCounts(int presentCount, int absentCount, int lateCount, int excusedCount)
    {
        PresentCount = Math.Max(0, presentCount);
        AbsentCount = Math.Max(0, absentCount);
        LateCount = Math.Max(0, lateCount);
        ExcusedCount = Math.Max(0, excusedCount);
    }

    public void OpenQrWindow(string token, string tokenHash, DateTimeOffset expiresAtUtc)
    {
        QrCodeToken = token;
        QrTokenHash = tokenHash;
        QrExpiresAtUtc = expiresAtUtc;
        IsQrActive = true;
    }

    public void CloseQrWindow()
    {
        IsQrActive = false;
    }

    public void Approve(string approvedBy, string? notes, DateTimeOffset now)
    {
        if (ApprovalStatus == AttendanceSessionApprovalStatus.Locked)
        {
            throw new InvalidOperationException("Attendance session is locked.");
        }

        ApprovalStatus = AttendanceSessionApprovalStatus.Approved;
        ApprovedBy = approvedBy.Trim();
        ApprovedAtUtc = now;
        ApprovalNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Reject(string reviewedBy, string? notes, DateTimeOffset now)
    {
        if (ApprovalStatus == AttendanceSessionApprovalStatus.Locked)
        {
            throw new InvalidOperationException("Attendance session is locked.");
        }

        ApprovalStatus = AttendanceSessionApprovalStatus.Rejected;
        ApprovedBy = reviewedBy.Trim();
        ApprovedAtUtc = now;
        ApprovalNotes = string.IsNullOrWhiteSpace(notes) ? "Rejected by approver" : notes.Trim();
    }

    public void Lock(string lockedBy, DateTimeOffset now)
    {
        ApprovalStatus = AttendanceSessionApprovalStatus.Locked;
        ApprovedBy ??= lockedBy.Trim();
        ApprovedAtUtc ??= now;
    }
}

public sealed class AttendanceRegisterRecord : AuditableEntity<Guid>, ITenantEntity
{
    private AttendanceRegisterRecord() { }

    public Guid TenantId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? CourseRegistrationId { get; private set; }
    public StudentSessionAttendanceStatus Status { get; private set; }
    public AttendanceCaptureMethod CaptureMethod { get; private set; }
    public DateTimeOffset MarkedAtUtc { get; private set; }
    public string MarkedBy { get; private set; } = string.Empty;
    public int? LateByMinutes { get; private set; }
    public Guid? BiometricDeviceId { get; private set; }
    public string? BiometricPunchId { get; private set; }
    public string? Remarks { get; private set; }
    public bool ParentNotified { get; private set; }
    public DateTimeOffset? ParentNotifiedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AttendanceRegisterRecord Create(
        Guid tenantId,
        Guid sessionId,
        Guid studentId,
        Guid? courseRegistrationId,
        StudentSessionAttendanceStatus status,
        AttendanceCaptureMethod captureMethod,
        DateTimeOffset markedAtUtc,
        string markedBy,
        int? lateByMinutes,
        Guid? biometricDeviceId,
        string? biometricPunchId,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        SessionId = sessionId,
        StudentId = studentId,
        CourseRegistrationId = courseRegistrationId,
        Status = status,
        CaptureMethod = captureMethod,
        MarkedAtUtc = markedAtUtc,
        MarkedBy = markedBy.Trim(),
        LateByMinutes = lateByMinutes,
        BiometricDeviceId = biometricDeviceId,
        BiometricPunchId = string.IsNullOrWhiteSpace(biometricPunchId) ? null : biometricPunchId.Trim(),
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void UpdateStatus(
        StudentSessionAttendanceStatus status,
        string updatedBy,
        int? lateByMinutes,
        string? remarks,
        DateTimeOffset now)
    {
        Status = status;
        MarkedBy = updatedBy.Trim();
        MarkedAtUtc = now;
        LateByMinutes = lateByMinutes;
        Remarks = string.IsNullOrWhiteSpace(remarks) ? Remarks : remarks.Trim();
    }

    public void MarkParentNotified(DateTimeOffset now)
    {
        ParentNotified = true;
        ParentNotifiedAtUtc = now;
    }
}

public sealed class AttendanceCorrectionRequest : AuditableEntity<Guid>, ITenantEntity
{
    private AttendanceCorrectionRequest() { }

    public Guid TenantId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid AttendanceRecordId { get; private set; }
    public Guid StudentId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public StudentSessionAttendanceStatus CurrentStatus { get; private set; }
    public StudentSessionAttendanceStatus RequestedStatus { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? SupportingNotes { get; private set; }
    public string RequestedBy { get; private set; } = string.Empty;
    public AttendanceCorrectionStatus Status { get; private set; } = AttendanceCorrectionStatus.Pending;
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public string? ReviewerComments { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AttendanceCorrectionRequest Create(
        Guid tenantId,
        Guid sessionId,
        Guid attendanceRecordId,
        Guid studentId,
        string requestNumber,
        StudentSessionAttendanceStatus currentStatus,
        StudentSessionAttendanceStatus requestedStatus,
        string reason,
        string? supportingNotes,
        string requestedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        SessionId = sessionId,
        AttendanceRecordId = attendanceRecordId,
        StudentId = studentId,
        RequestNumber = requestNumber.Trim().ToUpperInvariant(),
        CurrentStatus = currentStatus,
        RequestedStatus = requestedStatus,
        Reason = reason.Trim(),
        SupportingNotes = string.IsNullOrWhiteSpace(supportingNotes) ? null : supportingNotes.Trim(),
        RequestedBy = requestedBy.Trim(),
        Status = AttendanceCorrectionStatus.Pending
    };

    public void Approve(string reviewedBy, string? comments, DateTimeOffset now)
    {
        if (Status != AttendanceCorrectionStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot approve correction request in '{Status}' status.");
        }

        Status = AttendanceCorrectionStatus.Approved;
        ReviewedBy = reviewedBy.Trim();
        ReviewedAtUtc = now;
        ReviewerComments = string.IsNullOrWhiteSpace(comments) ? "Approved" : comments.Trim();
    }

    public void Reject(string reviewedBy, string? comments, DateTimeOffset now)
    {
        if (Status != AttendanceCorrectionStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot reject correction request in '{Status}' status.");
        }

        Status = AttendanceCorrectionStatus.Rejected;
        ReviewedBy = reviewedBy.Trim();
        ReviewedAtUtc = now;
        ReviewerComments = string.IsNullOrWhiteSpace(comments) ? "Rejected" : comments.Trim();
    }
}

public sealed class AttendanceShortageAlert : AuditableEntity<Guid>, ITenantEntity
{
    private AttendanceShortageAlert() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public decimal CurrentPercentage { get; private set; }
    public decimal RequiredPercentage { get; private set; }
    public ShortageAlertSeverity Severity { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public bool IsAcknowledged { get; private set; }
    public DateTimeOffset? AcknowledgedAtUtc { get; private set; }
    public bool ParentNotified { get; private set; }
    public DateTimeOffset? ParentNotifiedAtUtc { get; private set; }
    public DateTimeOffset GeneratedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AttendanceShortageAlert Create(
        Guid tenantId,
        Guid studentId,
        Guid? subjectId,
        Guid? semesterId,
        decimal currentPercentage,
        decimal requiredPercentage,
        ShortageAlertSeverity severity,
        string message,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        SubjectId = subjectId,
        SemesterId = semesterId,
        CurrentPercentage = currentPercentage,
        RequiredPercentage = requiredPercentage,
        Severity = severity,
        Message = message.Trim(),
        GeneratedAtUtc = now
    };

    public void Acknowledge(DateTimeOffset now)
    {
        IsAcknowledged = true;
        AcknowledgedAtUtc = now;
    }

    public void MarkParentNotified(DateTimeOffset now)
    {
        ParentNotified = true;
        ParentNotifiedAtUtc = now;
    }
}

public sealed class BiometricDeviceIntegration : AuditableEntity<Guid>, ITenantEntity
{
    private BiometricDeviceIntegration() { }

    public Guid TenantId { get; private set; }
    public string DeviceCode { get; private set; } = string.Empty;
    public string DeviceName { get; private set; } = string.Empty;
    public BiometricProviderType ProviderType { get; private set; }
    public string LocationLabel { get; private set; } = string.Empty;
    public Guid? ClassroomId { get; private set; }
    public string? EndpointUrl { get; private set; }
    public string? ApiKeyHash { get; private set; }
    public BiometricSyncStatus Status { get; private set; } = BiometricSyncStatus.Active;
    public DateTimeOffset? LastSyncAtUtc { get; private set; }
    public string? LastSyncMessage { get; private set; }
    public int TotalPunchesProcessed { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static BiometricDeviceIntegration Create(
        Guid tenantId,
        string deviceCode,
        string deviceName,
        BiometricProviderType providerType,
        string locationLabel,
        Guid? classroomId,
        string? endpointUrl,
        string? apiKeyHash) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DeviceCode = deviceCode.Trim().ToUpperInvariant(),
        DeviceName = deviceName.Trim(),
        ProviderType = providerType,
        LocationLabel = locationLabel.Trim(),
        ClassroomId = classroomId,
        EndpointUrl = string.IsNullOrWhiteSpace(endpointUrl) ? null : endpointUrl.Trim(),
        ApiKeyHash = apiKeyHash,
        Status = BiometricSyncStatus.Active
    };

    public void UpdateStatus(BiometricSyncStatus status, string? notes)
    {
        Status = status;
        LastSyncMessage = string.IsNullOrWhiteSpace(notes) ? LastSyncMessage : notes.Trim();
    }

    public void RecordSync(int newlyProcessed, string message, DateTimeOffset now)
    {
        LastSyncAtUtc = now;
        LastSyncMessage = message.Trim();
        TotalPunchesProcessed += Math.Max(0, newlyProcessed);
    }
}

public sealed class BiometricPunchLog : AuditableEntity<Guid>, ITenantEntity
{
    private BiometricPunchLog() { }

    public Guid TenantId { get; private set; }
    public Guid DeviceId { get; private set; }
    public string ExternalPunchId { get; private set; } = string.Empty;
    public string PersonIdentifier { get; private set; } = string.Empty;
    public Guid? MatchedStudentId { get; private set; }
    public Guid? MatchedSessionId { get; private set; }
    public DateTimeOffset PunchedAtUtc { get; private set; }
    public string Direction { get; private set; } = "In";
    public bool Processed { get; private set; }
    public string ProcessingOutcome { get; private set; } = string.Empty;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static BiometricPunchLog Create(
        Guid tenantId,
        Guid deviceId,
        string externalPunchId,
        string personIdentifier,
        Guid? matchedStudentId,
        Guid? matchedSessionId,
        DateTimeOffset punchedAtUtc,
        string direction,
        bool processed,
        string processingOutcome) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DeviceId = deviceId,
        ExternalPunchId = externalPunchId.Trim(),
        PersonIdentifier = personIdentifier.Trim(),
        MatchedStudentId = matchedStudentId,
        MatchedSessionId = matchedSessionId,
        PunchedAtUtc = punchedAtUtc,
        Direction = string.IsNullOrWhiteSpace(direction) ? "In" : direction.Trim(),
        Processed = processed,
        ProcessingOutcome = processingOutcome.Trim()
    };
}
