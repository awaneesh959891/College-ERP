using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;

namespace CollegeERP.Infrastructure.Services;

public sealed class TenantAccessGuard(ICurrentTenantService currentTenantService) : ITenantAccessGuard
{
    public void EnsureTenantAccess(Guid targetTenantId)
    {
        if (targetTenantId == Guid.Empty)
        {
            throw new TenantIsolationException("Target tenant identifier cannot be empty.");
        }

        if (currentTenantService.IsPlatformScope)
        {
            return;
        }

        if (currentTenantService.TenantId != targetTenantId)
        {
            throw new TenantIsolationException(
                $"Tenant '{currentTenantService.TenantId?.ToString() ?? "anonymous"}' is not authorized to access tenant '{targetTenantId}'.");
        }
    }

    public Guid RequireCurrentTenantId()
    {
        return currentTenantService.TenantId
            ?? throw new TenantIsolationException("An authenticated tenant context is required for this operation.");
    }
}
