namespace CollegeERP.Application.Abstractions;

public interface ICurrentTenantService
{
    Guid? TenantId { get; }
    string? TenantSlug { get; }
    bool HasTenant { get; }
    bool IsPlatformScope { get; }
}
