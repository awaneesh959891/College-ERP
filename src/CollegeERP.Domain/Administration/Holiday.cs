using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Holiday : AuditableEntity<Guid>, ITenantEntity
{
    private Holiday() { }

    public Guid TenantId { get; private set; }
    public Guid? AcademicYearId { get; private set; }
    public Guid? CampusId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateOnly Date { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public HolidayType HolidayType { get; private set; }
    public bool IsRecurring { get; private set; }
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Holiday Create(
        Guid tenantId,
        Guid? academicYearId,
        Guid? campusId,
        string name,
        DateOnly date,
        DateOnly? endDate,
        HolidayType holidayType,
        bool isRecurring,
        string? description) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AcademicYearId = academicYearId,
        CampusId = campusId,
        Name = name.Trim(),
        Date = date,
        EndDate = endDate,
        HolidayType = holidayType,
        IsRecurring = isRecurring,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
    };

    public void Update(
        Guid? academicYearId,
        Guid? campusId,
        string name,
        DateOnly date,
        DateOnly? endDate,
        HolidayType holidayType,
        bool isRecurring,
        string? description)
    {
        AcademicYearId = academicYearId;
        CampusId = campusId;
        Name = name.Trim();
        Date = date;
        EndDate = endDate;
        HolidayType = holidayType;
        IsRecurring = isRecurring;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
