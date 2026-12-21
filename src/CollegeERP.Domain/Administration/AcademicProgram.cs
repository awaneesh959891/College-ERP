using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class AcademicProgram : AuditableEntity<Guid>, ITenantEntity
{
    private AcademicProgram() { }

    public Guid TenantId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DegreeLevel DegreeLevel { get; private set; }
    public int DurationYears { get; private set; }
    public int TotalSemesters { get; private set; }
    public int TotalCredits { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AcademicProgram Create(
        Guid tenantId,
        Guid departmentId,
        string code,
        string name,
        DegreeLevel degreeLevel,
        int durationYears,
        int totalSemesters,
        int totalCredits,
        string? description,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DepartmentId = departmentId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        DegreeLevel = degreeLevel,
        DurationYears = Math.Max(1, durationYears),
        TotalSemesters = Math.Max(1, totalSemesters),
        TotalCredits = Math.Max(0, totalCredits),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = isActive
    };

    public void Update(
        Guid departmentId,
        string name,
        DegreeLevel degreeLevel,
        int durationYears,
        int totalSemesters,
        int totalCredits,
        string? description,
        bool isActive)
    {
        DepartmentId = departmentId;
        Name = name.Trim();
        DegreeLevel = degreeLevel;
        DurationYears = Math.Max(1, durationYears);
        TotalSemesters = Math.Max(1, totalSemesters);
        TotalCredits = Math.Max(0, totalCredits);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }
}
