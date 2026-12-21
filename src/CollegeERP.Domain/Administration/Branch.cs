using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Branch : AuditableEntity<Guid>, ITenantEntity
{
    private Branch() { }

    public Guid TenantId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? SpecializationArea { get; private set; }
    public int IntakeCapacity { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Branch Create(
        Guid tenantId,
        Guid courseId,
        Guid? departmentId,
        string code,
        string name,
        string? specializationArea,
        int intakeCapacity,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CourseId = courseId,
        DepartmentId = departmentId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        SpecializationArea = string.IsNullOrWhiteSpace(specializationArea) ? null : specializationArea.Trim(),
        IntakeCapacity = Math.Max(1, intakeCapacity),
        IsActive = isActive
    };

    public void Update(
        Guid courseId,
        Guid? departmentId,
        string name,
        string? specializationArea,
        int intakeCapacity,
        bool isActive)
    {
        CourseId = courseId;
        DepartmentId = departmentId;
        Name = name.Trim();
        SpecializationArea = string.IsNullOrWhiteSpace(specializationArea) ? null : specializationArea.Trim();
        IntakeCapacity = Math.Max(1, intakeCapacity);
        IsActive = isActive;
    }
}
