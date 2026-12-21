using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionFormConfig : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionFormConfig() { }

    public Guid TenantId { get; private set; }
    public Guid AdmissionCycleId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string FieldsJson { get; private set; } = "[]";
    public string RequiredDocumentsJson { get; private set; } = "[]";
    public string? Instructions { get; private set; }
    public int Version { get; private set; } = 1;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionFormConfig Create(
        Guid tenantId,
        Guid admissionCycleId,
        string name,
        string fieldsJson,
        string requiredDocumentsJson,
        string? instructions,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AdmissionCycleId = admissionCycleId,
        Name = name.Trim(),
        FieldsJson = string.IsNullOrWhiteSpace(fieldsJson) ? "[]" : fieldsJson,
        RequiredDocumentsJson = string.IsNullOrWhiteSpace(requiredDocumentsJson) ? "[]" : requiredDocumentsJson,
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim(),
        Version = 1,
        IsActive = isActive
    };

    public void Update(
        string name,
        string fieldsJson,
        string requiredDocumentsJson,
        string? instructions,
        bool isActive)
    {
        Name = name.Trim();
        FieldsJson = string.IsNullOrWhiteSpace(fieldsJson) ? "[]" : fieldsJson;
        RequiredDocumentsJson = string.IsNullOrWhiteSpace(requiredDocumentsJson) ? "[]" : requiredDocumentsJson;
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim();
        IsActive = isActive;
        Version++;
    }
}
