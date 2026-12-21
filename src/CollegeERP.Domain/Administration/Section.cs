using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Section : AuditableEntity<Guid>, ITenantEntity
{
    private Section() { }

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int MaxStrength { get; private set; }
    public string? ClassAdvisorName { get; private set; }
    public Guid? DefaultClassroomId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Section Create(
        Guid tenantId,
        Guid branchId,
        Guid academicYearId,
        Guid? semesterId,
        string code,
        string name,
        int maxStrength,
        string? classAdvisorName,
        Guid? defaultClassroomId,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        BranchId = branchId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        MaxStrength = Math.Max(1, maxStrength),
        ClassAdvisorName = string.IsNullOrWhiteSpace(classAdvisorName) ? null : classAdvisorName.Trim(),
        DefaultClassroomId = defaultClassroomId,
        IsActive = isActive
    };

    public void Update(
        Guid branchId,
        Guid academicYearId,
        Guid? semesterId,
        string name,
        int maxStrength,
        string? classAdvisorName,
        Guid? defaultClassroomId,
        bool isActive)
    {
        BranchId = branchId;
        AcademicYearId = academicYearId;
        SemesterId = semesterId;
        Name = name.Trim();
        MaxStrength = Math.Max(1, maxStrength);
        ClassAdvisorName = string.IsNullOrWhiteSpace(classAdvisorName) ? null : classAdvisorName.Trim();
        DefaultClassroomId = defaultClassroomId;
        IsActive = isActive;
    }
}
