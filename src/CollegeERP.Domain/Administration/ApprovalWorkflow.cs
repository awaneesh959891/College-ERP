using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class ApprovalWorkflow : AuditableEntity<Guid>, ITenantEntity
{
    private ApprovalWorkflow() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public WorkflowModule Module { get; private set; }
    public string? Description { get; private set; }
    public string StepsJson { get; private set; } = "[]";
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ApprovalWorkflow Create(
        Guid tenantId,
        string code,
        string name,
        WorkflowModule module,
        string? description,
        string stepsJson,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Module = module,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        StepsJson = stepsJson,
        IsActive = isActive
    };

    public void Update(
        string name,
        WorkflowModule module,
        string? description,
        string stepsJson,
        bool isActive)
    {
        Name = name.Trim();
        Module = module;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        StepsJson = stepsJson;
        IsActive = isActive;
    }
}
