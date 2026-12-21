using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Course : AuditableEntity<Guid>, ITenantEntity
{
    private Course() { }

    public Guid TenantId { get; private set; }
    public Guid ProgramId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public CourseDeliveryMode DeliveryMode { get; private set; }
    public int IntakeCapacity { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Course Create(
        Guid tenantId,
        Guid programId,
        string code,
        string name,
        string? description,
        CourseDeliveryMode deliveryMode,
        int intakeCapacity,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ProgramId = programId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        DeliveryMode = deliveryMode,
        IntakeCapacity = Math.Max(1, intakeCapacity),
        IsActive = isActive
    };

    public void Update(
        Guid programId,
        string name,
        string? description,
        CourseDeliveryMode deliveryMode,
        int intakeCapacity,
        bool isActive)
    {
        ProgramId = programId;
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        DeliveryMode = deliveryMode;
        IntakeCapacity = Math.Max(1, intakeCapacity);
        IsActive = isActive;
    }
}
