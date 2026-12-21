using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Faculty;

public sealed class FacultyQualification : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyQualification() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public string DegreeName { get; private set; } = string.Empty;
    public string FieldOfStudy { get; private set; } = string.Empty;
    public string Institution { get; private set; } = string.Empty;
    public string? UniversityOrBoard { get; private set; }
    public int CompletionYear { get; private set; }
    public string? GradeOrHonors { get; private set; }
    public bool IsHighestQualification { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyQualification Create(
        Guid tenantId,
        Guid facultyMemberId,
        string degreeName,
        string fieldOfStudy,
        string institution,
        string? universityOrBoard,
        int completionYear,
        string? gradeOrHonors,
        bool isHighestQualification) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        DegreeName = degreeName.Trim(),
        FieldOfStudy = fieldOfStudy.Trim(),
        Institution = institution.Trim(),
        UniversityOrBoard = string.IsNullOrWhiteSpace(universityOrBoard) ? null : universityOrBoard.Trim(),
        CompletionYear = completionYear,
        GradeOrHonors = string.IsNullOrWhiteSpace(gradeOrHonors) ? null : gradeOrHonors.Trim(),
        IsHighestQualification = isHighestQualification
    };

    public void Update(
        string degreeName,
        string fieldOfStudy,
        string institution,
        string? universityOrBoard,
        int completionYear,
        string? gradeOrHonors,
        bool isHighestQualification)
    {
        DegreeName = degreeName.Trim();
        FieldOfStudy = fieldOfStudy.Trim();
        Institution = institution.Trim();
        UniversityOrBoard = string.IsNullOrWhiteSpace(universityOrBoard) ? null : universityOrBoard.Trim();
        CompletionYear = completionYear;
        GradeOrHonors = string.IsNullOrWhiteSpace(gradeOrHonors) ? null : gradeOrHonors.Trim();
        IsHighestQualification = isHighestQualification;
    }
}

public sealed class FacultyEmploymentHistory : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyEmploymentHistory() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public string OrganizationName { get; private set; } = string.Empty;
    public string RoleTitle { get; private set; } = string.Empty;
    public string? DepartmentName { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public bool IsCurrent { get; private set; }
    public string? Responsibilities { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyEmploymentHistory Create(
        Guid tenantId,
        Guid facultyMemberId,
        string organizationName,
        string roleTitle,
        string? departmentName,
        DateOnly startDate,
        DateOnly? endDate,
        bool isCurrent,
        string? responsibilities) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        OrganizationName = organizationName.Trim(),
        RoleTitle = roleTitle.Trim(),
        DepartmentName = string.IsNullOrWhiteSpace(departmentName) ? null : departmentName.Trim(),
        StartDate = startDate,
        EndDate = isCurrent ? null : endDate,
        IsCurrent = isCurrent,
        Responsibilities = string.IsNullOrWhiteSpace(responsibilities) ? null : responsibilities.Trim()
    };

    public void Update(
        string organizationName,
        string roleTitle,
        string? departmentName,
        DateOnly startDate,
        DateOnly? endDate,
        bool isCurrent,
        string? responsibilities)
    {
        OrganizationName = organizationName.Trim();
        RoleTitle = roleTitle.Trim();
        DepartmentName = string.IsNullOrWhiteSpace(departmentName) ? null : departmentName.Trim();
        StartDate = startDate;
        EndDate = isCurrent ? null : endDate;
        IsCurrent = isCurrent;
        Responsibilities = string.IsNullOrWhiteSpace(responsibilities) ? null : responsibilities.Trim();
    }
}

public sealed class FacultyDepartmentAssignment : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyDepartmentAssignment() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public string RoleTitle { get; private set; } = "Faculty";
    public bool IsPrimary { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyDepartmentAssignment Create(
        Guid tenantId,
        Guid facultyMemberId,
        Guid departmentId,
        string roleTitle,
        bool isPrimary,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        DepartmentId = departmentId,
        RoleTitle = string.IsNullOrWhiteSpace(roleTitle) ? "Faculty" : roleTitle.Trim(),
        IsPrimary = isPrimary,
        EffectiveFrom = effectiveFrom,
        EffectiveTo = effectiveTo,
        IsActive = isActive
    };
}

public sealed class FacultyDocument : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyDocument() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public string DocumentCategory { get; private set; } = string.Empty;
    public string DocumentName { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public FacultyDocumentStatus Status { get; private set; } = FacultyDocumentStatus.Pending;
    public string? VerificationNotes { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyDocument Create(
        Guid tenantId,
        Guid facultyMemberId,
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
        FacultyMemberId = facultyMemberId,
        DocumentCategory = documentCategory.Trim(),
        DocumentName = documentName.Trim(),
        FileName = fileName.Trim(),
        StorageKey = storageKey,
        ContentType = contentType,
        SizeBytes = sizeBytes,
        Status = FacultyDocumentStatus.Pending,
        ExpiresOn = expiresOn
    };

    public void Review(FacultyDocumentStatus status, string? notes, string verifiedBy, DateTimeOffset now)
    {
        Status = status;
        VerificationNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        VerifiedBy = verifiedBy;
        VerifiedAtUtc = now;
    }
}
