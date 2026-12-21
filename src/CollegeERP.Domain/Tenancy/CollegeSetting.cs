using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Tenancy;

public sealed class CollegeSetting : AuditableEntity<Guid>, ITenantEntity
{
    private CollegeSetting()
    {
    }

    public Guid TenantId { get; private set; }
    public string Category { get; private set; } = "General";
    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public string ValueType { get; private set; } = "string";
    public string? Description { get; private set; }
    public bool IsSecret { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static CollegeSetting Create(
        Guid tenantId,
        string category,
        string key,
        string value,
        string valueType,
        string? description,
        bool isSecret)
    {
        return new CollegeSetting
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Category = category.Trim(),
            Key = key.Trim(),
            Value = value,
            ValueType = string.IsNullOrWhiteSpace(valueType) ? "string" : valueType.Trim().ToLowerInvariant(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            IsSecret = isSecret
        };
    }

    public void Update(string value, string valueType, string? description, bool isSecret)
    {
        Value = value;
        ValueType = string.IsNullOrWhiteSpace(valueType) ? "string" : valueType.Trim().ToLowerInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsSecret = isSecret;
    }
}
