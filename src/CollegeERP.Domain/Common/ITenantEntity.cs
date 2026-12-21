namespace CollegeERP.Domain.Common;

public interface ITenantEntity
{
    Guid TenantId { get; }
    void SetTenantId(Guid tenantId);
}
