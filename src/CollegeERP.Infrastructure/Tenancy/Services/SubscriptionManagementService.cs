using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class SubscriptionManagementService(
    CollegeErpDbContext dbContext,
    ICurrentTenantService currentTenant,
    ITenantFeatureService tenantFeatureService,
    ITenantAccessGuard tenantAccessGuard,
    ITenantExecutionScope tenantExecutionScope,
    ITenantCacheService cacheService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ISubscriptionManagementService
{
    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(
        bool publicOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.SubscriptionPlans.AsNoTracking();
        if (publicOnly)
        {
            query = query.Where(p => p.IsPublic && p.IsActive);
        }

        var plans = await query
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.MonthlyPrice)
            .ToListAsync(cancellationToken);

        var counts = await dbContext.CollegeSubscriptions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trial))
            .GroupBy(s => s.SubscriptionPlanId)
            .Select(g => new { PlanId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.PlanId, x => x.Count, cancellationToken);

        return plans.Select(p => MapPlanDto(p, counts.GetValueOrDefault(p.Id, 0))).ToList();
    }

    public async Task<SubscriptionPlanDto> CreatePlanAsync(
        CreateSubscriptionPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.SubscriptionPlans.AnyAsync(p => p.Code == code, cancellationToken))
        {
            throw new ConflictException($"Subscription plan '{code}' already exists.");
        }

        var plan = SubscriptionPlan.Create(
            code,
            request.Name,
            request.Description,
            request.MonthlyPrice,
            request.AnnualPrice,
            request.CurrencyCode,
            request.TrialDays,
            request.IsPublic,
            request.IsActive,
            request.SortOrder,
            request.MaxCampuses,
            request.MaxUsers,
            request.MaxStudents,
            request.MaxFaculty,
            request.MaxStorageMb,
            request.Features);

        dbContext.SubscriptionPlans.Add(plan);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "SUBSCRIPTION_PLAN_CREATED",
            nameof(SubscriptionPlan),
            plan.Id.ToString(),
            new { plan.Code, plan.Name, plan.MonthlyPrice },
            tenantId: null,
            cancellationToken: cancellationToken);

        return MapPlanDto(plan, 0);
    }

    public async Task<SubscriptionPlanDto> UpdatePlanAsync(
        Guid planId,
        UpdateSubscriptionPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var plan = await dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == planId, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), planId);

        plan.Update(
            request.Name,
            request.Description,
            request.MonthlyPrice,
            request.AnnualPrice,
            request.CurrencyCode,
            request.TrialDays,
            request.IsPublic,
            request.IsActive,
            request.SortOrder,
            request.MaxCampuses,
            request.MaxUsers,
            request.MaxStudents,
            request.MaxFaculty,
            request.MaxStorageMb,
            request.Features);

        await dbContext.SaveChangesAsync(cancellationToken);

        var subscriberIds = await dbContext.CollegeSubscriptions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.SubscriptionPlanId == planId)
            .Select(s => s.CollegeId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var collegeId in subscriberIds)
        {
            await cacheService.RemoveAsync(collegeId, "effective-features", cancellationToken);
        }

        await auditLogger.LogAsync(
            "SUBSCRIPTION_PLAN_UPDATED",
            nameof(SubscriptionPlan),
            plan.Id.ToString(),
            new { plan.Code, plan.Name, plan.MonthlyPrice },
            tenantId: null,
            cancellationToken: cancellationToken);

        return MapPlanDto(plan, subscriberIds.Count);
    }

    public Task<IReadOnlyList<SaasFeatureDefinitionDto>> GetFeatureCatalogAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SaasFeatureDefinitionDto> list = SaasFeatures.All
            .Select(f => new SaasFeatureDefinitionDto(f.Key, f.Name, f.Category, f.Description, f.MinimumTier))
            .ToList();
        return Task.FromResult(list);
    }

    public async Task<CollegeSubscriptionDto> GetCollegeSubscriptionAsync(
        Guid collegeId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        var dto = await (
            from s in dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
            join p in dbContext.SubscriptionPlans.AsNoTracking() on s.SubscriptionPlanId equals p.Id
            where !s.IsDeleted && s.CollegeId == collegeId
            orderby s.CreatedAtUtc descending
            select new CollegeSubscriptionDto(
                s.Id,
                s.CollegeId,
                s.SubscriptionPlanId,
                p.Code,
                p.Name,
                s.Status,
                s.BillingCycle,
                s.StartsAtUtc,
                s.CurrentPeriodStartUtc,
                s.CurrentPeriodEndUtc,
                s.TrialEndsAtUtc,
                s.CancelledAtUtc,
                s.AutoRenew,
                s.UnitPriceSnapshot,
                s.CurrencyCode,
                s.CustomMaxCampuses,
                s.CustomMaxUsers,
                s.CustomMaxStudents,
                s.CustomMaxFaculty,
                s.CustomMaxStorageMb,
                s.Notes)
        ).FirstOrDefaultAsync(cancellationToken);

        return dto ?? throw new NotFoundException(nameof(CollegeSubscription), collegeId);
    }

    public async Task<CollegeSubscriptionDto> AssignOrChangePlanAsync(
        Guid collegeId,
        AssignSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(College), collegeId);

        var plan = await dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == request.SubscriptionPlanId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), request.SubscriptionPlanId);

        var now = dateTimeProvider.UtcNow;
        using var _ = tenantExecutionScope.BeginTenantScope(college.Id, college.Slug);

        var subscription = await dbContext.CollegeSubscriptions
            .Where(s => s.CollegeId == collegeId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (subscription is null)
        {
            subscription = CollegeSubscription.Create(
                collegeId,
                plan,
                request.BillingCycle,
                startTrial: false,
                request.AutoRenew,
                now,
                request.Notes);
            dbContext.CollegeSubscriptions.Add(subscription);
        }
        else
        {
            subscription.ChangePlan(
                plan,
                request.BillingCycle,
                request.AutoRenew,
                now,
                request.CustomMaxCampuses,
                request.CustomMaxUsers,
                request.CustomMaxStudents,
                request.CustomMaxFaculty,
                request.CustomMaxStorageMb,
                request.Notes);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(collegeId, "effective-features", cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_SUBSCRIPTION_UPDATED",
            nameof(CollegeSubscription),
            subscription.Id.ToString(),
            new { Plan = plan.Code, request.BillingCycle, subscription.Status },
            collegeId,
            cancellationToken: cancellationToken);

        return await GetCollegeSubscriptionAsync(collegeId, cancellationToken);
    }

    public async Task<CollegeSubscriptionDto> TransitionLifecycleAsync(
        Guid collegeId,
        SubscriptionLifecycleRequest request,
        CancellationToken cancellationToken = default)
    {
        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(College), collegeId);

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id, college.Slug);

        var subscription = await dbContext.CollegeSubscriptions
            .Where(s => s.CollegeId == collegeId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(CollegeSubscription), collegeId);

        var now = dateTimeProvider.UtcNow;
        var action = request.Action.Trim().ToLowerInvariant();
        switch (action)
        {
            case "activate":
                subscription.Activate(now);
                break;
            case "renew":
                subscription.Renew(now);
                break;
            case "markpastdue":
                subscription.MarkPastDue(request.Notes);
                break;
            case "suspend":
                subscription.Suspend(request.Notes);
                break;
            case "cancel":
                subscription.Cancel(now, request.Notes);
                break;
            case "extendtrial":
                subscription.ExtendTrial(request.ExtraTrialDays ?? 14, now);
                break;
            default:
                throw new ValidationException(new Dictionary<string, string[]>
                {
                    ["action"] = ["Unsupported subscription lifecycle action."]
                });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(collegeId, "effective-features", cancellationToken);

        await auditLogger.LogAsync(
            $"SUBSCRIPTION_{action.ToUpperInvariant()}",
            nameof(CollegeSubscription),
            subscription.Id.ToString(),
            new { request.Action, subscription.Status, subscription.CurrentPeriodEndUtc },
            collegeId,
            cancellationToken: cancellationToken);

        return await GetCollegeSubscriptionAsync(collegeId, cancellationToken);
    }

    public async Task<IReadOnlyList<CollegeFeatureOverrideDto>> GetFeatureOverridesAsync(
        Guid collegeId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        var overrides = await dbContext.CollegeFeatureOverrides
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(o => !o.IsDeleted && o.TenantId == collegeId)
            .OrderBy(o => o.FeatureKey)
            .ToListAsync(cancellationToken);

        return overrides.Select(o => new CollegeFeatureOverrideDto(
            o.Id,
            o.FeatureKey,
            o.IsEnabled,
            o.Reason,
            o.ExpiresAtUtc,
            o.UpdatedAtUtc ?? o.CreatedAtUtc)).ToList();
    }

    public async Task<IReadOnlyList<CollegeFeatureOverrideDto>> SetFeatureOverridesAsync(
        Guid collegeId,
        SetFeatureOverridesRequest request,
        CancellationToken cancellationToken = default)
    {
        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(College), collegeId);

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id, college.Slug);

        var existing = await dbContext.CollegeFeatureOverrides
            .Where(o => o.TenantId == collegeId)
            .ToListAsync(cancellationToken);

        var incomingKeys = request.Overrides
            .Select(o => o.FeatureKey.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = dateTimeProvider.UtcNow;
        foreach (var stale in existing.Where(e => !incomingKeys.Contains(e.FeatureKey)))
        {
            stale.SoftDelete(now, "system");
        }

        foreach (var item in request.Overrides)
        {
            var normalizedKey = item.FeatureKey.Trim().ToLowerInvariant();
            var match = existing.FirstOrDefault(e => string.Equals(e.FeatureKey, normalizedKey, StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                dbContext.CollegeFeatureOverrides.Add(CollegeFeatureOverride.Create(
                    collegeId,
                    normalizedKey,
                    item.IsEnabled,
                    item.Reason,
                    item.ExpiresAtUtc));
            }
            else
            {
                match.Restore();
                match.Update(item.IsEnabled, item.Reason, item.ExpiresAtUtc);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(collegeId, "effective-features", cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_FEATURES_UPDATED",
            nameof(CollegeFeatureOverride),
            collegeId.ToString(),
            new { OverrideCount = request.Overrides.Count },
            collegeId,
            cancellationToken: cancellationToken);

        return await GetFeatureOverridesAsync(collegeId, cancellationToken);
    }

    public async Task<TenantEntitlementsDto> GetEffectiveEntitlementsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var isPlatformScope = currentTenant.IsPlatformScope;
        var targetCollegeId = isPlatformScope ? collegeId : currentTenant.TenantId;

        if (isPlatformScope && !targetCollegeId.HasValue)
        {
            var allEnabled = SaasFeatures.All.ToDictionary(
                f => f.Key,
                _ => true,
                StringComparer.OrdinalIgnoreCase);

            return new TenantEntitlementsDto(
                CollegeId: null,
                PlanCode: "PLATFORM",
                PlanName: "Platform Super Admin",
                SubscriptionStatus: "Active",
                IsPlatformScope: true,
                EffectiveFeatures: allEnabled);
        }

        if (!targetCollegeId.HasValue)
        {
            return new TenantEntitlementsDto(
                CollegeId: null,
                PlanCode: null,
                PlanName: null,
                SubscriptionStatus: null,
                IsPlatformScope: false,
                EffectiveFeatures: new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase));
        }

        var resolvedId = targetCollegeId.Value;
        using var _ = tenantExecutionScope.BeginTenantScope(resolvedId);

        var subInfo = await (
            from s in dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
            join p in dbContext.SubscriptionPlans.AsNoTracking() on s.SubscriptionPlanId equals p.Id
            where !s.IsDeleted && s.CollegeId == resolvedId
            orderby s.CreatedAtUtc descending
            select new
            {
                p.Code,
                p.Name,
                s.Status
            }
        ).FirstOrDefaultAsync(cancellationToken);

        var effectiveFeatures = await tenantFeatureService.GetEffectiveFeaturesAsync(resolvedId, cancellationToken);

        return new TenantEntitlementsDto(
            CollegeId: resolvedId,
            PlanCode: subInfo?.Code,
            PlanName: subInfo?.Name,
            SubscriptionStatus: subInfo?.Status.ToString(),
            IsPlatformScope: isPlatformScope,
            EffectiveFeatures: effectiveFeatures);
    }

    private static SubscriptionPlanDto MapPlanDto(SubscriptionPlan plan, int activeCount) => new(
        plan.Id,
        plan.Code,
        plan.Name,
        plan.Description,
        plan.MonthlyPrice,
        plan.AnnualPrice,
        plan.CurrencyCode,
        plan.TrialDays,
        plan.IsPublic,
        plan.IsActive,
        plan.SortOrder,
        plan.MaxCampuses,
        plan.MaxUsers,
        plan.MaxStudents,
        plan.MaxFaculty,
        plan.MaxStorageMb,
        plan.GetFeatures(),
        activeCount);
}
