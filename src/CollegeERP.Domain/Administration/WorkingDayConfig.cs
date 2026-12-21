using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class WorkingDayConfig : AuditableEntity<Guid>, ITenantEntity
{
    private WorkingDayConfig() { }

    public Guid TenantId { get; private set; }
    public Guid? CampusId { get; private set; }
    public int DayOfWeek { get; private set; } // 0 = Sunday .. 6 = Saturday
    public bool IsWorkingDay { get; private set; }
    public bool IsHalfDay { get; private set; }
    public string StartTime { get; private set; } = "09:00";
    public string EndTime { get; private set; } = "17:00";
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WorkingDayConfig Create(
        Guid tenantId,
        Guid? campusId,
        int dayOfWeek,
        bool isWorkingDay,
        bool isHalfDay,
        string startTime,
        string endTime,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CampusId = campusId,
        DayOfWeek = Math.Clamp(dayOfWeek, 0, 6),
        IsWorkingDay = isWorkingDay,
        IsHalfDay = isWorkingDay && isHalfDay,
        StartTime = startTime.Trim(),
        EndTime = endTime.Trim(),
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void Update(bool isWorkingDay, bool isHalfDay, string startTime, string endTime, string? notes)
    {
        IsWorkingDay = isWorkingDay;
        IsHalfDay = isWorkingDay && isHalfDay;
        StartTime = startTime.Trim();
        EndTime = endTime.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
