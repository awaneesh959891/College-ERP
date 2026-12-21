using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Students;

public sealed class StudentGuardian : AuditableEntity<Guid>, ITenantEntity
{
    private StudentGuardian() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public GuardianRelationship Relationship { get; private set; }
    public string PhoneNumber { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? Occupation { get; private set; }
    public string? Address { get; private set; }
    public bool IsPrimaryGuardian { get; private set; }
    public bool ReceivesPortalNotifications { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentGuardian Create(
        Guid tenantId,
        Guid studentId,
        string fullName,
        GuardianRelationship relationship,
        string phoneNumber,
        string? email,
        string? occupation,
        string? address,
        bool isPrimaryGuardian,
        bool receivesPortalNotifications) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        FullName = fullName.Trim(),
        Relationship = relationship,
        PhoneNumber = phoneNumber.Trim(),
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
        Occupation = string.IsNullOrWhiteSpace(occupation) ? null : occupation.Trim(),
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
        IsPrimaryGuardian = isPrimaryGuardian,
        ReceivesPortalNotifications = receivesPortalNotifications
    };

    public void Update(
        string fullName,
        GuardianRelationship relationship,
        string phoneNumber,
        string? email,
        string? occupation,
        string? address,
        bool isPrimaryGuardian,
        bool receivesPortalNotifications)
    {
        FullName = fullName.Trim();
        Relationship = relationship;
        PhoneNumber = phoneNumber.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Occupation = string.IsNullOrWhiteSpace(occupation) ? null : occupation.Trim();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        IsPrimaryGuardian = isPrimaryGuardian;
        ReceivesPortalNotifications = receivesPortalNotifications;
    }
}

public sealed class StudentEmergencyContact : AuditableEntity<Guid>, ITenantEntity
{
    private StudentEmergencyContact() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string ContactName { get; private set; } = string.Empty;
    public string Relationship { get; private set; } = string.Empty;
    public string PrimaryPhone { get; private set; } = string.Empty;
    public string? SecondaryPhone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public int PriorityOrder { get; private set; } = 1;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentEmergencyContact Create(
        Guid tenantId,
        Guid studentId,
        string contactName,
        string relationship,
        string primaryPhone,
        string? secondaryPhone,
        string? email,
        string? address,
        int priorityOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        ContactName = contactName.Trim(),
        Relationship = relationship.Trim(),
        PrimaryPhone = primaryPhone.Trim(),
        SecondaryPhone = string.IsNullOrWhiteSpace(secondaryPhone) ? null : secondaryPhone.Trim(),
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
        PriorityOrder = Math.Max(1, priorityOrder)
    };

    public void Update(
        string contactName,
        string relationship,
        string primaryPhone,
        string? secondaryPhone,
        string? email,
        string? address,
        int priorityOrder)
    {
        ContactName = contactName.Trim();
        Relationship = relationship.Trim();
        PrimaryPhone = primaryPhone.Trim();
        SecondaryPhone = string.IsNullOrWhiteSpace(secondaryPhone) ? null : secondaryPhone.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        PriorityOrder = Math.Max(1, priorityOrder);
    }
}

public sealed class StudentAcademicHistory : AuditableEntity<Guid>, ITenantEntity
{
    private StudentAcademicHistory() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string QualificationLevel { get; private set; } = string.Empty;
    public string InstitutionName { get; private set; } = string.Empty;
    public string? BoardOrUniversity { get; private set; }
    public int PassingYear { get; private set; }
    public decimal? PercentageOrGpa { get; private set; }
    public string? GradeOrDivision { get; private set; }
    public string? RollOrRegistrationNumber { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentAcademicHistory Create(
        Guid tenantId,
        Guid studentId,
        string qualificationLevel,
        string institutionName,
        string? boardOrUniversity,
        int passingYear,
        decimal? percentageOrGpa,
        string? gradeOrDivision,
        string? rollOrRegistrationNumber,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        QualificationLevel = qualificationLevel.Trim(),
        InstitutionName = institutionName.Trim(),
        BoardOrUniversity = string.IsNullOrWhiteSpace(boardOrUniversity) ? null : boardOrUniversity.Trim(),
        PassingYear = passingYear,
        PercentageOrGpa = percentageOrGpa,
        GradeOrDivision = string.IsNullOrWhiteSpace(gradeOrDivision) ? null : gradeOrDivision.Trim(),
        RollOrRegistrationNumber = string.IsNullOrWhiteSpace(rollOrRegistrationNumber) ? null : rollOrRegistrationNumber.Trim(),
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void Update(
        string qualificationLevel,
        string institutionName,
        string? boardOrUniversity,
        int passingYear,
        decimal? percentageOrGpa,
        string? gradeOrDivision,
        string? rollOrRegistrationNumber,
        string? remarks)
    {
        QualificationLevel = qualificationLevel.Trim();
        InstitutionName = institutionName.Trim();
        BoardOrUniversity = string.IsNullOrWhiteSpace(boardOrUniversity) ? null : boardOrUniversity.Trim();
        PassingYear = passingYear;
        PercentageOrGpa = percentageOrGpa;
        GradeOrDivision = string.IsNullOrWhiteSpace(gradeOrDivision) ? null : gradeOrDivision.Trim();
        RollOrRegistrationNumber = string.IsNullOrWhiteSpace(rollOrRegistrationNumber) ? null : rollOrRegistrationNumber.Trim();
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
    }
}

public sealed class StudentDocument : AuditableEntity<Guid>, ITenantEntity
{
    private StudentDocument() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string DocumentCategory { get; private set; } = string.Empty;
    public string DocumentName { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public StudentDocumentStatus Status { get; private set; } = StudentDocumentStatus.Pending;
    public string? VerificationNotes { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentDocument Create(
        Guid tenantId,
        Guid studentId,
        string documentCategory,
        string documentName,
        string fileName,
        string storageKey,
        string contentType,
        long sizeBytes,
        DateOnly? expiresOn) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        DocumentCategory = documentCategory.Trim(),
        DocumentName = documentName.Trim(),
        FileName = fileName.Trim(),
        StorageKey = storageKey,
        ContentType = contentType,
        SizeBytes = sizeBytes,
        Status = StudentDocumentStatus.Pending,
        ExpiresOn = expiresOn
    };

    public void Review(StudentDocumentStatus status, string? notes, string verifiedBy, DateTimeOffset now)
    {
        Status = status;
        VerificationNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        VerifiedBy = verifiedBy;
        VerifiedAtUtc = now;
    }
}

public sealed class StudentIdCard : AuditableEntity<Guid>, ITenantEntity
{
    private StudentIdCard() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string CardNumber { get; private set; } = string.Empty;
    public string QrPayload { get; private set; } = string.Empty;
    public DateOnly IssuedOn { get; private set; }
    public DateOnly ValidUntil { get; private set; }
    public IdCardStatus Status { get; private set; } = IdCardStatus.Active;
    public string? Reason { get; private set; }
    public string? IssuedBy { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentIdCard Create(
        Guid tenantId,
        Guid studentId,
        string cardNumber,
        string qrPayload,
        DateOnly issuedOn,
        DateOnly validUntil,
        string? reason,
        string? issuedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        CardNumber = cardNumber.Trim().ToUpperInvariant(),
        QrPayload = qrPayload,
        IssuedOn = issuedOn,
        ValidUntil = validUntil,
        Status = IdCardStatus.Active,
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
        IssuedBy = issuedBy
    };

    public void UpdateStatus(IdCardStatus status, string? reason)
    {
        Status = status;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Reason = reason.Trim();
        }
    }
}
