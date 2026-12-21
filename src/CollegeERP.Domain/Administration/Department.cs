using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Department : AuditableEntity<Guid>, ITenantEntity
{
    private Department() { }

    public Guid TenantId { get; private set; }
    public Guid? CampusId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? ShortName { get; private set; }
    public string? HeadOfDepartmentName { get; private set; }
    public string? Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Department Create(
        Guid tenantId,
        Guid? campusId,
        string code,
        string name,
        string? shortName,
        string? headOfDepartmentName,
        string? email,
        string? phoneNumber,
        string? description,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CampusId = campusId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        ShortName = string.IsNullOrWhiteSpace(shortName) ? null : shortName.Trim(),
        HeadOfDepartmentName = string.IsNullOrWhiteSpace(headOfDepartmentName) ? null : headOfDepartmentName.Trim(),
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = isActive
    };

    public void Update(
        Guid? campusId,
        string name,
        string? shortName,
        string? headOfDepartmentName,
        string? email,
        string? phoneNumber,
        string? description,
        bool isActive)
    {
        CampusId = campusId;
        Name = name.Trim();
        ShortName = string.IsNullOrWhiteSpace(shortName) ? null : shortName.Trim();
        HeadOfDepartmentName = string.IsNullOrWhiteSpace(headOfDepartmentName) ? null : headOfDepartmentName.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }
}
