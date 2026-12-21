using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class AcademicCalendarEvent : AuditableEntity<Guid>, ITenantEntity
{
    private AcademicCalendarEvent() { }

    public Guid TenantId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public CalendarEventType EventType { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string? Description { get; private set; }
    public bool IsPublished { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AcademicCalendarEvent Create(
        Guid tenantId,
        Guid academicYearId,
        Guid? semesterId,
        string title,
        CalendarEventType eventType,
        DateOnly startDate,
        DateOnly? endDate,
        string? description,
        bool isPublished) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        Title = title.Trim(),
        EventType = eventType,
        StartDate = startDate,
        EndDate = endDate,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsPublished = isPublished
    };

    public void Update(
        Guid academicYearId,
        Guid? semesterId,
        string title,
        CalendarEventType eventType,
        DateOnly startDate,
        DateOnly? endDate,
        string? description,
        bool isPublished)
    {
        AcademicYearId = academicYearId;
        SemesterId = semesterId;
        Title = title.Trim();
        EventType = eventType;
        StartDate = startDate;
        EndDate = endDate;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsPublished = isPublished;
    }
}
