using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Subject : AuditableEntity<Guid>, ITenantEntity
{
    private Subject() { }

    public Guid TenantId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }
    public int SemesterNumber { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public SubjectType SubjectType { get; private set; }
    public decimal Credits { get; private set; }
    public int MaxMarks { get; private set; }
    public int PassingMarks { get; private set; }
    public int WeeklyHours { get; private set; }
    public bool IsElective { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Subject Create(
        Guid tenantId,
        Guid departmentId,
        Guid? branchId,
        int semesterNumber,
        string code,
        string name,
        SubjectType subjectType,
        decimal credits,
        int maxMarks,
        int passingMarks,
        int weeklyHours,
        bool isElective,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DepartmentId = departmentId,
        BranchId = branchId,
        SemesterNumber = Math.Clamp(semesterNumber, 1, 16),
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        SubjectType = subjectType,
        Credits = Math.Max(0m, credits),
        MaxMarks = Math.Max(1, maxMarks),
        PassingMarks = Math.Clamp(passingMarks, 0, Math.Max(1, maxMarks)),
        WeeklyHours = Math.Max(1, weeklyHours),
        IsElective = isElective,
        IsActive = isActive
    };

    public void Update(
        Guid departmentId,
        Guid? branchId,
        int semesterNumber,
        string name,
        SubjectType subjectType,
        decimal credits,
        int maxMarks,
        int passingMarks,
        int weeklyHours,
        bool isElective,
        bool isActive)
    {
        DepartmentId = departmentId;
        BranchId = branchId;
        SemesterNumber = Math.Clamp(semesterNumber, 1, 16);
        Name = name.Trim();
        SubjectType = subjectType;
        Credits = Math.Max(0m, credits);
        MaxMarks = Math.Max(1, maxMarks);
        PassingMarks = Math.Clamp(passingMarks, 0, Math.Max(1, maxMarks));
        WeeklyHours = Math.Max(1, weeklyHours);
        IsElective = isElective;
        IsActive = isActive;
    }
}
