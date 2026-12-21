using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class EnrolledStudentRecord : AuditableEntity<Guid>, ITenantEntity
{
    private EnrolledStudentRecord() { }

    public Guid TenantId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public string StudentIdNumber { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public Guid AcademicYearId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? SectionId { get; private set; }
    public ReservationCategory Category { get; private set; }
    public DateOnly AdmissionDate { get; private set; }
    public DateTimeOffset EnrolledAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static EnrolledStudentRecord Create(
        Guid tenantId,
        Guid applicationId,
        string studentIdNumber,
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        Guid academicYearId,
        Guid courseId,
        Guid? branchId,
        Guid? sectionId,
        ReservationCategory category,
        DateOnly admissionDate,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ApplicationId = applicationId,
        StudentIdNumber = studentIdNumber.Trim().ToUpperInvariant(),
        FirstName = firstName.Trim(),
        LastName = lastName.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PhoneNumber = phoneNumber.Trim(),
        AcademicYearId = academicYearId,
        CourseId = courseId,
        BranchId = branchId,
        SectionId = sectionId,
        Category = category,
        AdmissionDate = admissionDate,
        EnrolledAtUtc = now
    };
}
