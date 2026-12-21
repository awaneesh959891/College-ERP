using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CollegeERP.Infrastructure.Persistence.Interceptors;

public sealed class TenantEnforcementInterceptor(ICurrentTenantService currentTenantService) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        EnforceTenantIsolation(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        EnforceTenantIsolation(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void EnforceTenantIsolation(DbContext? context)
    {
        if (context is null || currentTenantService.IsPlatformScope)
        {
            return;
        }

        var tenantEntries = context.ChangeTracker.Entries<ITenantEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        if (tenantEntries.Count == 0)
        {
            return;
        }

        var currentTenantId = currentTenantService.TenantId
            ?? throw new TenantIsolationException("Tenant context is required for tenant-scoped operations.");

        foreach (var entry in tenantEntries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.TenantId == Guid.Empty)
                    {
                        entry.Entity.SetTenantId(currentTenantId);
                    }
                    else if (entry.Entity.TenantId != currentTenantId)
                    {
                        throw new TenantIsolationException(
                            $"Cannot create entity for tenant '{entry.Entity.TenantId}' from tenant '{currentTenantId}'.");
                    }
                    break;

                case EntityState.Modified:
                case EntityState.Deleted:
                    if (entry.Entity.TenantId != currentTenantId)
                    {
                        throw new TenantIsolationException(
                            $"Cannot modify entity belonging to tenant '{entry.Entity.TenantId}' from tenant '{currentTenantId}'.");
                    }
                    break;
            }
        }
    }
}
