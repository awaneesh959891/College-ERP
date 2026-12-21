using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Semester : AuditableEntity<Guid>, ITenantEntity
{
    private Semester() { }

    public Guid TenantId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int SequenceNumber { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public DateOnly? RegistrationDeadline { get; private set; }
    public DateOnly? ExamStartDate { get; private set; }
    public bool IsCurrent { get; private set; }
    public AcademicPeriodStatus Status { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Semester Create(
        Guid tenantId,
        Guid academicYearId,
        string code,
        string name,
        int sequenceNumber,
        DateOnly startDate,
        DateOnly endDate,
        DateOnly? registrationDeadline,
        DateOnly? examStartDate,
        bool isCurrent,
        AcademicPeriodStatus status) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AcademicYearId = academicYearId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        SequenceNumber = Math.Clamp(sequenceNumber, 1, 16),
        StartDate = startDate,
        EndDate = endDate,
        RegistrationDeadline = registrationDeadline,
        ExamStartDate = examStartDate,
        IsCurrent = isCurrent,
        Status = status
    };

    public void Update(
        Guid academicYearId,
        string name,
        int sequenceNumber,
        DateOnly startDate,
        DateOnly endDate,
        DateOnly? registrationDeadline,
        DateOnly? examStartDate,
        bool isCurrent,
        AcademicPeriodStatus status)
    {
        AcademicYearId = academicYearId;
        Name = name.Trim();
        SequenceNumber = Math.Clamp(sequenceNumber, 1, 16);
        StartDate = startDate;
        EndDate = endDate;
        RegistrationDeadline = registrationDeadline;
        ExamStartDate = examStartDate;
        IsCurrent = isCurrent;
        Status = status;
    }

    public void SetCurrent(bool isCurrent) => IsCurrent = isCurrent;
}
