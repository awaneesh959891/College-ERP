using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Students;

public sealed class StudentSemesterRegistration : AuditableEntity<Guid>, ITenantEntity
{
    private StudentSemesterRegistration() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid SemesterId { get; private set; }
    public Guid? SectionId { get; private set; }
    public int YearOfStudy { get; private set; }
    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Registered;
    public decimal TotalCredits { get; private set; }
    public decimal? SemesterGpa { get; private set; }
    public decimal? AttendancePercentage { get; private set; }
    public DateTimeOffset RegisteredAtUtc { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentSemesterRegistration Create(
        Guid tenantId,
        Guid studentId,
        Guid academicYearId,
        Guid semesterId,
        Guid? sectionId,
        int yearOfStudy,
        decimal totalCredits,
        string? remarks,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        SectionId = sectionId,
        YearOfStudy = Math.Max(1, yearOfStudy),
        Status = RegistrationStatus.Registered,
        TotalCredits = Math.Max(0m, totalCredits),
        RegisteredAtUtc = now,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void UpdateStatus(RegistrationStatus status, decimal? semesterGpa, decimal? attendancePercentage, string? remarks)
    {
        Status = status;
        if (semesterGpa.HasValue)
        {
            SemesterGpa = Math.Round(Math.Clamp(semesterGpa.Value, 0m, 10m), 2);
        }
        if (attendancePercentage.HasValue)
        {
            AttendancePercentage = Math.Round(Math.Clamp(attendancePercentage.Value, 0m, 100m), 2);
        }
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            Remarks = remarks.Trim();
        }
    }

    public void SetTotalCredits(decimal totalCredits) => TotalCredits = Math.Max(0m, totalCredits);
}

public sealed class StudentCourseRegistration : AuditableEntity<Guid>, ITenantEntity
{
    private StudentCourseRegistration() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid SemesterId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid? SectionId { get; private set; }
    public decimal Credits { get; private set; }
    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Registered;
    public bool IsRepeatAttempt { get; private set; }
    public decimal? AttendancePercentage { get; private set; }
    public decimal? InternalMarks { get; private set; }
    public decimal? ExternalMarks { get; private set; }
    public decimal? TotalMarks { get; private set; }
    public string? LetterGrade { get; private set; }
    public decimal? GradePoints { get; private set; }
    public DateTimeOffset RegisteredAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentCourseRegistration Create(
        Guid tenantId,
        Guid studentId,
        Guid academicYearId,
        Guid semesterId,
        Guid subjectId,
        Guid? sectionId,
        decimal credits,
        bool isRepeatAttempt,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        SubjectId = subjectId,
        SectionId = sectionId,
        Credits = Math.Max(0m, credits),
        Status = RegistrationStatus.Registered,
        IsRepeatAttempt = isRepeatAttempt,
        RegisteredAtUtc = now
    };

    public void UpdateAcademics(
        RegistrationStatus status,
        decimal? attendancePercentage,
        decimal? internalMarks,
        decimal? externalMarks,
        string? letterGrade,
        decimal? gradePoints)
    {
        Status = status;
        if (attendancePercentage.HasValue)
        {
            AttendancePercentage = Math.Round(Math.Clamp(attendancePercentage.Value, 0m, 100m), 2);
        }
        InternalMarks = internalMarks;
        ExternalMarks = externalMarks;
        if (internalMarks.HasValue || externalMarks.HasValue)
        {
            TotalMarks = (internalMarks ?? 0m) + (externalMarks ?? 0m);
        }
        LetterGrade = string.IsNullOrWhiteSpace(letterGrade) ? null : letterGrade.Trim().ToUpperInvariant();
        GradePoints = gradePoints.HasValue ? Math.Round(Math.Clamp(gradePoints.Value, 0m, 10m), 2) : null;
    }
}

public sealed class StudentLifecycleEvent : AuditableEntity<Guid>, ITenantEntity
{
    private StudentLifecycleEvent() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public LifecycleActionType ActionType { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Details { get; private set; } = string.Empty;
    public string? PreviousState { get; private set; }
    public string? NewState { get; private set; }
    public string PerformedBy { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentLifecycleEvent Create(
        Guid tenantId,
        Guid studentId,
        LifecycleActionType actionType,
        string title,
        string details,
        string? previousState,
        string? newState,
        string performedBy,
        DateTimeOffset occurredAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        ActionType = actionType,
        Title = title.Trim(),
        Details = details.Trim(),
        PreviousState = previousState,
        NewState = newState,
        PerformedBy = performedBy.Trim(),
        OccurredAtUtc = occurredAtUtc
    };
}

public sealed class StudentDisciplinaryRecord : AuditableEntity<Guid>, ITenantEntity
{
    private StudentDisciplinaryRecord() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string IncidentCode { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateOnly IncidentDate { get; private set; }
    public DisciplinarySeverity Severity { get; private set; }
    public DisciplinaryStatus Status { get; private set; } = DisciplinaryStatus.Open;
    public string? ActionTaken { get; private set; }
    public string ReportedBy { get; private set; } = string.Empty;
    public string? ResolvedBy { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentDisciplinaryRecord Create(
        Guid tenantId,
        Guid studentId,
        string incidentCode,
        string title,
        string description,
        DateOnly incidentDate,
        DisciplinarySeverity severity,
        string reportedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        IncidentCode = incidentCode.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        Description = description.Trim(),
        IncidentDate = incidentDate,
        Severity = severity,
        Status = DisciplinaryStatus.Open,
        ReportedBy = reportedBy.Trim()
    };

    public void Update(DisciplinaryStatus status, string? actionTaken, string? resolvedBy, DateTimeOffset now)
    {
        Status = status;
        ActionTaken = string.IsNullOrWhiteSpace(actionTaken) ? ActionTaken : actionTaken.Trim();
        if (status is DisciplinaryStatus.Resolved or DisciplinaryStatus.Dismissed)
        {
            ResolvedBy = resolvedBy;
            ResolvedAtUtc = now;
        }
    }
}

public sealed class StudentRequest : AuditableEntity<Guid>, ITenantEntity
{
    private StudentRequest() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public StudentRequestCategory Category { get; private set; }
    public StudentRequestPriority Priority { get; private set; } = StudentRequestPriority.Normal;
    public string Subject { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public StudentRequestStatus Status { get; private set; } = StudentRequestStatus.Submitted;
    public string? ResolutionNotes { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentRequest Create(
        Guid tenantId,
        Guid studentId,
        string requestNumber,
        StudentRequestCategory category,
        StudentRequestPriority priority,
        string subject,
        string description,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        RequestNumber = requestNumber.Trim().ToUpperInvariant(),
        Category = category,
        Priority = priority,
        Subject = subject.Trim(),
        Description = description.Trim(),
        Status = StudentRequestStatus.Submitted,
        SubmittedAtUtc = now
    };

    public void UpdateStatus(
        StudentRequestStatus status,
        string? resolutionNotes,
        string? assignedTo,
        DateTimeOffset now)
    {
        Status = status;
        if (!string.IsNullOrWhiteSpace(resolutionNotes))
        {
            ResolutionNotes = resolutionNotes.Trim();
        }
        if (!string.IsNullOrWhiteSpace(assignedTo))
        {
            AssignedTo = assignedTo.Trim();
        }
        if (status is StudentRequestStatus.Completed or StudentRequestStatus.Rejected or StudentRequestStatus.Cancelled)
        {
            ResolvedAtUtc = now;
        }
    }
}

public sealed class StudentCertificate : AuditableEntity<Guid>, ITenantEntity
{
    private StudentCertificate() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string CertificateNumber { get; private set; } = string.Empty;
    public CertificateType CertificateType { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Purpose { get; private set; } = string.Empty;
    public string RenderedBody { get; private set; } = string.Empty;
    public string VerificationCode { get; private set; } = string.Empty;
    public CertificateStatus Status { get; private set; } = CertificateStatus.Issued;
    public DateOnly IssuedDate { get; private set; }
    public string IssuedBy { get; private set; } = string.Empty;
    public string? RevocationReason { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentCertificate Create(
        Guid tenantId,
        Guid studentId,
        string certificateNumber,
        CertificateType certificateType,
        string title,
        string purpose,
        string renderedBody,
        string verificationCode,
        DateOnly issuedDate,
        string issuedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        CertificateNumber = certificateNumber.Trim().ToUpperInvariant(),
        CertificateType = certificateType,
        Title = title.Trim(),
        Purpose = purpose.Trim(),
        RenderedBody = renderedBody,
        VerificationCode = verificationCode.Trim().ToUpperInvariant(),
        Status = CertificateStatus.Issued,
        IssuedDate = issuedDate,
        IssuedBy = issuedBy.Trim()
    };

    public void Revoke(string reason, DateTimeOffset now)
    {
        if (Status == CertificateStatus.Revoked)
        {
            throw new InvalidOperationException("Certificate is already revoked.");
        }

        Status = CertificateStatus.Revoked;
        RevocationReason = reason.Trim();
        RevokedAtUtc = now;
    }
}

public sealed class StudentCommunication : AuditableEntity<Guid>, ITenantEntity
{
    private StudentCommunication() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public CommunicationChannel Channel { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string MessageBody { get; private set; } = string.Empty;
    public string RecipientAddress { get; private set; } = string.Empty;
    public string SentBy { get; private set; } = string.Empty;
    public DateTimeOffset SentAtUtc { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentCommunication Create(
        Guid tenantId,
        Guid studentId,
        CommunicationChannel channel,
        string subject,
        string messageBody,
        string recipientAddress,
        string sentBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        Channel = channel,
        Subject = subject.Trim(),
        MessageBody = messageBody.Trim(),
        RecipientAddress = recipientAddress.Trim(),
        SentBy = sentBy.Trim(),
        SentAtUtc = now,
        IsRead = false
    };

    public void MarkRead(DateTimeOffset now)
    {
        if (!IsRead)
        {
            IsRead = true;
            ReadAtUtc = now;
        }
    }
}
