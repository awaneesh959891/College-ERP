using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Tenancy;

public sealed class CollegeFeatureOverride : AuditableEntity<Guid>, ITenantEntity
{
    private CollegeFeatureOverride()
    {
    }

    public Guid TenantId { get; private set; }
    public string FeatureKey { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static CollegeFeatureOverride Create(
        Guid tenantId,
        string featureKey,
        bool isEnabled,
        string? reason,
        DateTimeOffset? expiresAtUtc)
    {
        return new CollegeFeatureOverride
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FeatureKey = featureKey.Trim().ToLowerInvariant(),
            IsEnabled = isEnabled,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            ExpiresAtUtc = expiresAtUtc
        };
    }

    public void Update(bool isEnabled, string? reason, DateTimeOffset? expiresAtUtc)
    {
        IsEnabled = isEnabled;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        ExpiresAtUtc = expiresAtUtc;
    }

    public bool IsEffective(DateTimeOffset now) =>
        !ExpiresAtUtc.HasValue || ExpiresAtUtc.Value > now;
}
