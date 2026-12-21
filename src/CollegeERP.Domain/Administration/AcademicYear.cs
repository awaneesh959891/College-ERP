using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class AcademicYear : AuditableEntity<Guid>, ITenantEntity
{
    private AcademicYear() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public bool IsCurrent { get; private set; }
    public AcademicPeriodStatus Status { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AcademicYear Create(
        Guid tenantId,
        string code,
        string name,
        DateOnly startDate,
        DateOnly endDate,
        bool isCurrent,
        AcademicPeriodStatus status) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        StartDate = startDate,
        EndDate = endDate,
        IsCurrent = isCurrent,
        Status = status
    };

    public void Update(
        string name,
        DateOnly startDate,
        DateOnly endDate,
        bool isCurrent,
        AcademicPeriodStatus status)
    {
        Name = name.Trim();
        StartDate = startDate;
        EndDate = endDate;
        IsCurrent = isCurrent;
        Status = status;
    }

    public void SetCurrent(bool isCurrent) => IsCurrent = isCurrent;
}
