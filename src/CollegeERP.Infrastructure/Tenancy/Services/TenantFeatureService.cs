using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class TenantFeatureService(
    CollegeErpDbContext dbContext,
    ITenantCacheService cacheService,
    ITenantAccessGuard tenantAccessGuard,
    IDateTimeProvider dateTimeProvider) : ITenantFeatureService
{
    public async Task<bool> IsFeatureEnabledAsync(
        Guid tenantId,
        string featureKey,
        CancellationToken cancellationToken = default)
    {
        var effective = await GetEffectiveFeaturesAsync(tenantId, cancellationToken);
        return effective.TryGetValue(featureKey.Trim().ToLowerInvariant(), out var enabled) && enabled;
    }

    public async Task EnsureFeatureEnabledAsync(
        Guid tenantId,
        string featureKey,
        CancellationToken cancellationToken = default)
    {
        var enabled = await IsFeatureEnabledAsync(tenantId, featureKey, cancellationToken);
        if (!enabled)
        {
            throw new ForbiddenAccessException(
                $"Feature '{featureKey}' is not included in this college's current subscription plan or overrides.");
        }
    }

    public async Task<IReadOnlyDictionary<string, bool>> GetEffectiveFeaturesAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);

        return await cacheService.GetOrCreateAsync(
            tenantId,
            "effective-features",
            async ct =>
            {
                var now = dateTimeProvider.UtcNow;

                var subscription = await dbContext.CollegeSubscriptions
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(s => !s.IsDeleted && s.CollegeId == tenantId)
                    .OrderByDescending(s => s.CreatedAtUtc)
                    .FirstOrDefaultAsync(ct);

                var planFeatures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (subscription is not null && subscription.AllowsPlatformUsage(now))
                {
                    var plan = await dbContext.SubscriptionPlans
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == subscription.SubscriptionPlanId, ct);

                    if (plan is not null)
                    {
                        foreach (var f in plan.GetFeatures())
                        {
                            planFeatures.Add(f);
                        }
                    }
                }

                var overrides = await dbContext.CollegeFeatureOverrides
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(o => !o.IsDeleted && o.TenantId == tenantId)
                    .ToListAsync(ct);

                var overrideLookup = overrides
                    .Where(o => o.IsEffective(now))
                    .ToDictionary(o => o.FeatureKey, o => o.IsEnabled, StringComparer.OrdinalIgnoreCase);

                var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                foreach (var def in SaasFeatures.All)
                {
                    var enabled = overrideLookup.TryGetValue(def.Key, out var ov)
                        ? ov
                        : planFeatures.Contains(def.Key);
                    result[def.Key] = enabled;
                }

                return (IReadOnlyDictionary<string, bool>)result;
            },
            TimeSpan.FromMinutes(5),
            cancellationToken);
    }
}
