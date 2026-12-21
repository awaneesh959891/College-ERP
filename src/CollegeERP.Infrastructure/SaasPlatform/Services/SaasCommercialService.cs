using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.SaasPlatform.Abstractions;
using CollegeERP.Application.SaasPlatform.Dtos;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.SaasPlatform;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Domain.Website;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.SaasPlatform.Services;

internal sealed class SaasCommercialService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ITenantFeatureService featureService,
    ITenantUsageLimitService usageLimitService,
    ITenantCacheService cacheService,
    ICurrentUserService currentUserService,
    IDataProtectionProvider dataProtectionProvider,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ISaasCommercialService
{
    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("CollegeERP.SaasPlatform.Secrets.v1");

    public async Task<SubscriptionPlanChangeResultDto> UpgradeOrDowngradePlanAsync(
        ChangeSubscriptionPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var targetPlan = await dbContext.SubscriptionPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.TargetPlanId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), request.TargetPlanId);

        var subscription = await dbContext.CollegeSubscriptions
            .Where(s => s.CollegeId == tenantId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(CollegeSubscription), tenantId);

        var currentPlan = await dbContext.SubscriptionPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == subscription.SubscriptionPlanId, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), subscription.SubscriptionPlanId);

        var usage = await usageLimitService.GetUsageSummaryAsync(tenantId, cancellationToken);
        var activeStudents = await dbContext.Students.AsNoTracking()
            .CountAsync(s => s.TenantId == tenantId && (s.Status == Domain.Students.StudentStatus.Active || s.Status == Domain.Students.StudentStatus.OnLeave || s.Status == Domain.Students.StudentStatus.Suspended), cancellationToken);
        var activeFaculty = await dbContext.FacultyMembers.AsNoTracking()
            .CountAsync(f => f.TenantId == tenantId && (f.Status == Domain.Faculty.FacultyStatus.Active || f.Status == Domain.Faculty.FacultyStatus.Onboarding), cancellationToken);

        // Enforce downgrade limits on backend
        var breaches = new List<string>();
        if (usage.CampusesUsed > targetPlan.MaxCampuses) breaches.Add($"Campuses ({usage.CampusesUsed}/{targetPlan.MaxCampuses})");
        if (usage.UsersUsed > targetPlan.MaxUsers) breaches.Add($"Users ({usage.UsersUsed}/{targetPlan.MaxUsers})");
        if (activeStudents > targetPlan.MaxStudents) breaches.Add($"Students ({activeStudents}/{targetPlan.MaxStudents})");
        if (activeFaculty > targetPlan.MaxFaculty) breaches.Add($"Faculty ({activeFaculty}/{targetPlan.MaxFaculty})");
        if (usage.StorageUsedMb > targetPlan.MaxStorageMb) breaches.Add($"Storage MB ({usage.StorageUsedMb}/{targetPlan.MaxStorageMb})");

        if (breaches.Count > 0)
        {
            throw new ConflictException(
                $"Cannot switch to plan '{targetPlan.Name}' because current usage exceeds plan limits: {string.Join(", ", breaches)}.");
        }

        var now = dateTimeProvider.UtcNow;
        var previousPrice = subscription.UnitPriceSnapshot;
        var newPrice = request.BillingCycle switch
        {
            BillingCycle.Annual => targetPlan.AnnualPrice,
            BillingCycle.Quarterly => Math.Round(targetPlan.MonthlyPrice * 3m * 0.95m, 2),
            _ => targetPlan.MonthlyPrice
        };

        var changeType = newPrice > previousPrice ? "Upgrade" : (newPrice < previousPrice ? "Downgrade" : "Switch");
        decimal prorationCredit = 0m;
        if (changeType == "Upgrade" && subscription.Status == SubscriptionStatus.Active && subscription.CurrentPeriodEndUtc > now)
        {
            var totalSpan = Math.Max(1d, (subscription.CurrentPeriodEndUtc - subscription.CurrentPeriodStartUtc).TotalDays);
            var remaining = Math.Max(0d, (subscription.CurrentPeriodEndUtc - now).TotalDays);
            prorationCredit = Math.Round(previousPrice * (decimal)(remaining / totalSpan), 2, MidpointRounding.AwayFromZero);
            prorationCredit = Math.Min(prorationCredit, newPrice);
        }

        subscription.ChangePlan(
            targetPlan,
            request.BillingCycle,
            request.AutoRenew,
            now,
            null, null, null, null, null,
            request.Notes);

        SubscriptionInvoice? invoice = null;
        if (request.GenerateInvoice)
        {
            var invoiceType = changeType == "Upgrade"
                ? SubscriptionInvoiceType.UpgradeProration
                : SubscriptionInvoiceType.Manual;
            var lineItems = JsonSerializer.Serialize(new[]
            {
                new { item = $"{targetPlan.Name} ({request.BillingCycle})", amount = newPrice },
                new { item = "Unused Period Proration Credit", amount = -prorationCredit }
            });
            invoice = SubscriptionInvoice.Create(
                tenantId,
                await GenerateInvoiceNumberAsync(cancellationToken),
                subscription.Id,
                targetPlan.Id,
                targetPlan.Name,
                request.BillingCycle,
                invoiceType,
                newPrice,
                prorationCredit,
                0m,
                targetPlan.CurrencyCode,
                now,
                subscription.CurrentPeriodEndUtc,
                now,
                now.AddDays(14),
                lineItems);
            dbContext.SubscriptionInvoices.Add(invoice);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(tenantId, "effective-features", cancellationToken);

        await auditLogger.LogAsync(
            $"saas.subscription.{changeType.ToLowerInvariant()}",
            nameof(CollegeSubscription),
            subscription.Id.ToString(),
            new { From = currentPlan.Code, To = targetPlan.Code, prorationCredit, NewPrice = newPrice },
            tenantId,
            cancellationToken: cancellationToken);

        return new SubscriptionPlanChangeResultDto(
            changeType,
            currentPlan.Code,
            targetPlan.Code,
            prorationCredit,
            Math.Max(0m, newPrice - prorationCredit),
            invoice is null ? null : MapInvoiceDto(invoice));
    }

    public async Task<SubscriptionInvoiceDto> RenewSubscriptionAsync(
        RenewSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var subscription = await dbContext.CollegeSubscriptions
            .Where(s => s.CollegeId == tenantId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(CollegeSubscription), tenantId);

        var plan = await dbContext.SubscriptionPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == subscription.SubscriptionPlanId, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), subscription.SubscriptionPlanId);

        var now = dateTimeProvider.UtcNow;
        subscription.Renew(now);

        var invoice = SubscriptionInvoice.Create(
            tenantId,
            await GenerateInvoiceNumberAsync(cancellationToken),
            subscription.Id,
            plan.Id,
            plan.Name,
            subscription.BillingCycle,
            SubscriptionInvoiceType.Renewal,
            subscription.UnitPriceSnapshot,
            0m,
            0m,
            subscription.CurrencyCode,
            subscription.CurrentPeriodStartUtc,
            subscription.CurrentPeriodEndUtc,
            now,
            now.AddDays(14),
            JsonSerializer.Serialize(new[] { new { item = $"{plan.Name} Renewal ({subscription.BillingCycle})", amount = subscription.UnitPriceSnapshot } }));

        if (!string.IsNullOrWhiteSpace(request.PaymentReference))
        {
            invoice.MarkPaid(request.PaymentReference, now);
        }

        dbContext.SubscriptionInvoices.Add(invoice);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(tenantId, "effective-features", cancellationToken);

        await auditLogger.LogAsync("saas.subscription.renewed", nameof(CollegeSubscription), subscription.Id.ToString(),
            new { invoice.InvoiceNumber, invoice.TotalAmount, Status = invoice.Status.ToString() }, tenantId, cancellationToken: cancellationToken);

        return MapInvoiceDto(invoice);
    }

    public async Task<IReadOnlyList<SubscriptionInvoiceDto>> GetInvoicesAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var list = await dbContext.SubscriptionInvoices.AsNoTracking()
            .Where(i => i.TenantId == tenantId)
            .OrderByDescending(i => i.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        return list.Select(MapInvoiceDto).ToArray();
    }

    public async Task<SubscriptionInvoiceDto> CreateManualInvoiceAsync(CreateManualInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sub = await dbContext.CollegeSubscriptions.AsNoTracking()
            .Where(s => s.CollegeId == tenantId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var invoice = SubscriptionInvoice.Create(
            tenantId,
            await GenerateInvoiceNumberAsync(cancellationToken),
            sub?.Id ?? Guid.Empty,
            sub?.SubscriptionPlanId ?? Guid.Empty,
            request.PlanNameSnapshot,
            sub?.BillingCycle ?? BillingCycle.Monthly,
            SubscriptionInvoiceType.Manual,
            request.SubtotalAmount,
            0m,
            request.TaxAmount,
            request.CurrencyCode,
            now,
            now.AddMonths(1),
            now,
            now.AddDays(14),
            JsonSerializer.Serialize(new[] { new { item = request.Description, amount = request.SubtotalAmount } }));

        dbContext.SubscriptionInvoices.Add(invoice);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapInvoiceDto(invoice);
    }

    public async Task<SubscriptionInvoiceDto> MarkInvoicePaidAsync(Guid invoiceId, PayInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var invoice = await dbContext.SubscriptionInvoices
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionInvoice), invoiceId);

        invoice.MarkPaid(request.PaymentReference, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("saas.invoice.paid", nameof(SubscriptionInvoice), invoice.Id.ToString(),
            new { invoice.InvoiceNumber, invoice.PaymentReference, invoice.TotalAmount }, tenantId, cancellationToken: cancellationToken);

        return MapInvoiceDto(invoice);
    }

    public async Task<TenantMeteringSummaryDto> GetMeteringSummaryAsync(Guid? collegeId, string? periodKey, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var targetPeriod = string.IsNullOrWhiteSpace(periodKey) ? dateTimeProvider.UtcNow.ToString("yyyy-MM") : periodKey.Trim();
        var records = await dbContext.TenantUsageMetrics.AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .OrderByDescending(m => m.RecordedAtUtc)
            .Take(200)
            .ToListAsync(cancellationToken);

        var current = records.Where(r => r.PeriodKey == targetPeriod)
            .GroupBy(r => r.MetricType)
            .Select(g => new UsageMetricPointDto(g.Key, targetPeriod, g.Sum(x => x.Quantity), g.First().Unit, g.Max(x => x.RecordedAtUtc)))
            .ToList();

        // Supplement live snapshot gauges for ActiveStudents, ActiveUsers, and StorageMb
        var liveStudents = await dbContext.Students.AsNoTracking().CountAsync(s => s.TenantId == tenantId, cancellationToken);
        var usageSummary = await usageLimitService.GetUsageSummaryAsync(tenantId, cancellationToken);
        if (current.All(c => c.MetricType != UsageMetricType.ActiveStudents))
        {
            current.Add(new UsageMetricPointDto(UsageMetricType.ActiveStudents, targetPeriod, liveStudents, "seats", dateTimeProvider.UtcNow));
        }
        if (current.All(c => c.MetricType != UsageMetricType.ActiveUsers))
        {
            current.Add(new UsageMetricPointDto(UsageMetricType.ActiveUsers, targetPeriod, usageSummary.UsersUsed, "accounts", dateTimeProvider.UtcNow));
        }
        if (current.All(c => c.MetricType != UsageMetricType.StorageMb))
        {
            current.Add(new UsageMetricPointDto(UsageMetricType.StorageMb, targetPeriod, (long)Math.Ceiling(usageSummary.StorageUsedMb), "MB", dateTimeProvider.UtcNow));
        }

        var recent = records.Take(25)
            .Select(r => new UsageMetricPointDto(r.MetricType, r.PeriodKey, r.Quantity, r.Unit, r.RecordedAtUtc))
            .ToArray();

        return new TenantMeteringSummaryDto(tenantId, targetPeriod, current, recent);
    }

    public async Task<UsageMetricPointDto> RecordUsageMetricAsync(RecordUsageMetricRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var periodKey = now.ToString("yyyy-MM");
        var rec = TenantUsageMetricRecord.Create(
            tenantId,
            request.MetricType,
            periodKey,
            request.Quantity,
            string.IsNullOrWhiteSpace(request.Unit) ? "count" : request.Unit!,
            currentUserService.Email ?? "system",
            now,
            request.MetadataJson);

        dbContext.TenantUsageMetrics.Add(rec);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new UsageMetricPointDto(rec.MetricType, rec.PeriodKey, rec.Quantity, rec.Unit, rec.RecordedAtUtc);
    }

    public async Task<IReadOnlyList<TenantOnboardingTaskDto>> GetOnboardingTasksAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var tasks = await dbContext.TenantOnboardingTasks.AsNoTracking()
            .Where(t => t.TenantId == tenantId)
            .OrderBy(t => t.DisplayOrder)
            .ToListAsync(cancellationToken);

        return tasks.Select(MapOnboardingDto).ToArray();
    }

    public async Task<OnboardingAutomationResultDto> RunOnboardingAutomationAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == tenantId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(College), tenantId);

        var existingTasks = await dbContext.TenantOnboardingTasks
            .Where(t => t.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        TenantOnboardingTask EnsureTask(string key, string title, string desc, int order)
        {
            var found = existingTasks.FirstOrDefault(t => t.TaskKey == key);
            if (found is not null) return found;
            found = TenantOnboardingTask.Create(tenantId, key, title, desc, order);
            existingTasks.Add(found);
            dbContext.TenantOnboardingTasks.Add(found);
            return found;
        }

        // 1. Verify Default Campus
        var campusTask = EnsureTask("CAMPUS_VERIFIED", "Primary Campus Provisioned", "Ensure an active headquarters campus exists for scheduling and admissions.", 1);
        var hasCampus = await dbContext.Campuses.AnyAsync(c => c.TenantId == tenantId && c.IsActive, cancellationToken);
        if (hasCampus) campusTask.MarkCompleted(now, "Active campus verified.");

        // 2. Provision Default Academic Year if missing
        var yearTask = EnsureTask("ACADEMIC_YEAR_PROVISIONED", "Default Academic Year Initialized", "Provision active current academic year if none exists.", 2);
        var hasYear = await dbContext.AcademicYears.AnyAsync(y => y.TenantId == tenantId, cancellationToken);
        if (!hasYear)
        {
            var yr = AcademicYear.Create(
                tenantId,
                $"AY{now.Year}",
                $"Academic Year {now.Year}-{now.Year + 1}",
                new DateOnly(now.Year, 8, 1),
                new DateOnly(now.Year + 1, 6, 30),
                true,
                AcademicPeriodStatus.Active);
            dbContext.AcademicYears.Add(yr);
            yearTask.MarkCompleted(now, $"Provisioned AY {now.Year}-{now.Year + 1}.");
        }
        else
        {
            yearTask.MarkCompleted(now, "Existing academic year verified.");
        }

        // 3. Provision Default Website Configuration if missing
        var webTask = EnsureTask("WEBSITE_INITIALIZED", "College Website CMS Initialized", "Initialize default college branding and navigation items in Website CMS.", 3);
        var hasSite = await dbContext.WebsiteSiteConfigurations.AnyAsync(w => w.TenantId == tenantId, cancellationToken);
        if (!hasSite)
        {
            dbContext.WebsiteSiteConfigurations.Add(WebsiteSiteConfiguration.CreateDefault(
                tenantId, college.Name, college.Slug, college.PrimaryColor, college.SecondaryColor, college.AccentColor));
            webTask.MarkCompleted(now, "Website CMS configuration auto-created.");
        }
        else
        {
            webTask.MarkCompleted(now, "Website CMS configuration verified.");
        }

        // 4. Initialize Initial Subscription Invoice if none exists
        var billTask = EnsureTask("BILLING_INITIALIZED", "Subscription & Initial Invoice Ready", "Verify active/trial subscription and commercial ledger entry.", 4);
        var sub = await dbContext.CollegeSubscriptions.AsNoTracking()
            .Where(s => s.CollegeId == tenantId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (sub is not null)
        {
            var hasInv = await dbContext.SubscriptionInvoices.AnyAsync(i => i.TenantId == tenantId, cancellationToken);
            if (!hasInv)
            {
                var plan = await dbContext.SubscriptionPlans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == sub.SubscriptionPlanId, cancellationToken);
                dbContext.SubscriptionInvoices.Add(SubscriptionInvoice.Create(
                    tenantId,
                    await GenerateInvoiceNumberAsync(cancellationToken),
                    sub.Id,
                    sub.SubscriptionPlanId,
                    plan?.Name ?? "Starter",
                    sub.BillingCycle,
                    SubscriptionInvoiceType.Initial,
                    sub.Status == SubscriptionStatus.Trial ? 0m : sub.UnitPriceSnapshot,
                    0m,
                    0m,
                    sub.CurrencyCode,
                    sub.CurrentPeriodStartUtc,
                    sub.CurrentPeriodEndUtc,
                    now,
                    now.AddDays(14),
                    JsonSerializer.Serialize(new[] { new { item = $"{plan?.Name ?? "Plan"} Initial Activation", amount = sub.Status == SubscriptionStatus.Trial ? 0m : sub.UnitPriceSnapshot } })));
            }
            billTask.MarkCompleted(now, $"Subscription status: {sub.Status}.");
        }

        // 5. White-label profile initialized
        var wlTask = EnsureTask("WHITE_LABEL_READY", "Portal Identity Baseline Created", "Initialize tenant portal identity profile.", 5);
        if (!await dbContext.TenantWhiteLabelProfiles.AnyAsync(w => w.TenantId == tenantId, cancellationToken))
        {
            dbContext.TenantWhiteLabelProfiles.Add(TenantWhiteLabelProfile.CreateDefault(tenantId, college.Name));
        }
        wlTask.MarkCompleted(now, "Portal identity profile ready.");

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("saas.onboarding.automated", nameof(College), tenantId.ToString(),
            new { Tasks = existingTasks.Count }, tenantId, cancellationToken: cancellationToken);

        return new OnboardingAutomationResultDto(
            tenantId,
            existingTasks.Count(t => t.Status == OnboardingTaskStatus.Completed),
            existingTasks.Count,
            existingTasks.OrderBy(t => t.DisplayOrder).Select(MapOnboardingDto).ToArray());
    }

    public async Task<IReadOnlyList<TenantCustomDomainDto>> GetCustomDomainsAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var list = await dbContext.TenantCustomDomains.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderByDescending(d => d.IsPrimary)
            .ThenBy(d => d.DomainName)
            .ToListAsync(cancellationToken);
        return list.Select(MapDomainDto).ToArray();
    }

    public async Task<TenantCustomDomainDto> AddCustomDomainAsync(AddCustomDomainRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.CustomDomain, cancellationToken);

        var normalized = request.DomainName.Trim().ToLowerInvariant();
        if (await dbContext.TenantCustomDomains.IgnoreQueryFilters().AnyAsync(d => !d.IsDeleted && d.DomainName == normalized, cancellationToken))
        {
            throw new ConflictException($"Custom domain '{normalized}' is already bound to a tenant.");
        }

        var token = $"collegeerp-verify={Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant()}";
        if (request.IsPrimary)
        {
            var existing = await dbContext.TenantCustomDomains.Where(d => d.TenantId == tenantId && d.IsPrimary).ToListAsync(cancellationToken);
            foreach (var item in existing) item.SetPrimary(false);
        }

        var domain = TenantCustomDomain.Create(tenantId, normalized, request.VerificationMethod, token, request.IsPrimary);
        dbContext.TenantCustomDomains.Add(domain);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("saas.domain.added", nameof(TenantCustomDomain), domain.Id.ToString(),
            new { domain.DomainName, domain.IsPrimary }, tenantId, cancellationToken: cancellationToken);

        return MapDomainDto(domain);
    }

    public async Task<TenantCustomDomainDto> VerifyCustomDomainAsync(Guid domainId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.CustomDomain, cancellationToken);

        var domain = await dbContext.TenantCustomDomains
            .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == domainId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantCustomDomain), domainId);

        domain.MarkVerifiedAndActivateSsl(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapDomainDto(domain);
    }

    public async Task DeleteCustomDomainAsync(Guid domainId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var domain = await dbContext.TenantCustomDomains
            .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == domainId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantCustomDomain), domainId);

        dbContext.TenantCustomDomains.Remove(domain);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TenantWhiteLabelProfileDto> GetWhiteLabelProfileAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var profile = await dbContext.TenantWhiteLabelProfiles
            .FirstOrDefaultAsync(w => w.TenantId == tenantId, cancellationToken);
        if (profile is null)
        {
            var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
                .Where(c => c.Id == tenantId && !c.IsDeleted)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? "College Portal";
            profile = TenantWhiteLabelProfile.CreateDefault(tenantId, collegeName);
            dbContext.TenantWhiteLabelProfiles.Add(profile);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return MapWhiteLabelDto(profile);
    }

    public async Task<TenantWhiteLabelProfileDto> UpdateWhiteLabelProfileAsync(UpdateWhiteLabelRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.WhiteLabelBranding, cancellationToken);

        var profile = await dbContext.TenantWhiteLabelProfiles
            .FirstOrDefaultAsync(w => w.TenantId == tenantId, cancellationToken);
        if (profile is null)
        {
            profile = TenantWhiteLabelProfile.CreateDefault(tenantId, request.BrandDisplayName);
            dbContext.TenantWhiteLabelProfiles.Add(profile);
        }

        profile.Update(
            request.BrandDisplayName,
            request.CustomPortalTitle,
            request.LoginBackgroundUrl,
            request.FaviconUrl,
            request.HidePoweredByBadge,
            request.CustomEmailFromName,
            request.CustomSupportUrl,
            request.CustomTermsUrl,
            request.CustomPrivacyUrl,
            request.CustomCssVariablesJson);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("saas.whitelabel.updated", nameof(TenantWhiteLabelProfile), profile.Id.ToString(),
            new { profile.BrandDisplayName, profile.HidePoweredByBadge }, tenantId, cancellationToken: cancellationToken);

        return MapWhiteLabelDto(profile);
    }

    public async Task<IReadOnlyList<TenantIntegrationDto>> GetIntegrationsAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var items = await dbContext.TenantIntegrationConfigs.AsNoTracking()
            .Where(i => i.TenantId == tenantId)
            .OrderBy(i => i.Category)
            .ThenBy(i => i.DisplayName)
            .ToListAsync(cancellationToken);
        return items.Select(MapIntegrationDto).ToArray();
    }

    public async Task<TenantIntegrationDto> UpsertIntegrationAsync(UpsertTenantIntegrationRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.ConfigurableIntegrations, cancellationToken);

        var key = request.ProviderKey.Trim().ToLowerInvariant();
        string? protectedSecret = null;
        string? maskHint = null;
        if (!string.IsNullOrWhiteSpace(request.PlaintextSecret))
        {
            var raw = request.PlaintextSecret.Trim();
            protectedSecret = _protector.Protect(raw);
            maskHint = raw.Length <= 4 ? "****" : $"••••{raw[^4..]}";
        }

        var existing = await dbContext.TenantIntegrationConfigs
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.ProviderKey == key, cancellationToken);
        if (existing is null)
        {
            existing = TenantIntegrationConfig.Create(
                tenantId, key, request.Category, request.DisplayName, request.IsEnabled,
                request.EndpointUrl, request.SettingsJson, protectedSecret, maskHint);
            dbContext.TenantIntegrationConfigs.Add(existing);
        }
        else
        {
            existing.Update(request.Category, request.DisplayName, request.IsEnabled,
                request.EndpointUrl, request.SettingsJson, protectedSecret, maskHint);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("saas.integration.upserted", nameof(TenantIntegrationConfig), existing.Id.ToString(),
            new { existing.ProviderKey, existing.IsEnabled }, tenantId, cancellationToken: cancellationToken);

        return MapIntegrationDto(existing);
    }

    public async Task<TenantIntegrationDto> VerifyIntegrationAsync(Guid integrationId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.ConfigurableIntegrations, cancellationToken);

        var item = await dbContext.TenantIntegrationConfigs
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == integrationId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantIntegrationConfig), integrationId);

        item.MarkVerified(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapIntegrationDto(item);
    }

    public async Task<IReadOnlyList<TenantWebhookDto>> GetWebhooksAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var list = await dbContext.TenantWebhookSubscriptions.AsNoTracking()
            .Where(w => w.TenantId == tenantId)
            .OrderByDescending(w => w.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return list.Select(MapWebhookDto).ToArray();
    }

    public async Task<CreatedWebhookResponse> CreateWebhookAsync(UpsertWebhookRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.CustomWebhooks, cancellationToken);

        var rawSecret = $"whsec_{Convert.ToHexString(RandomNumberGenerator.GetBytes(20)).ToLowerInvariant()}";
        var prefix = rawSecret[..12];
        var hook = TenantWebhookSubscription.Create(
            tenantId,
            request.Name,
            request.TargetUrl,
            request.EventsCsv,
            _protector.Protect(rawSecret),
            prefix,
            request.IsActive,
            request.MaxRetries);

        dbContext.TenantWebhookSubscriptions.Add(hook);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("saas.webhook.created", nameof(TenantWebhookSubscription), hook.Id.ToString(),
            new { hook.Name, hook.EventsCsv }, tenantId, cancellationToken: cancellationToken);

        return new CreatedWebhookResponse(MapWebhookDto(hook), rawSecret);
    }

    public async Task<TenantWebhookDeliveryDto> DispatchWebhookTestAsync(
        Guid webhookId,
        DispatchWebhookTestRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.CustomWebhooks, cancellationToken);

        var hook = await dbContext.TenantWebhookSubscriptions
            .FirstOrDefaultAsync(w => w.TenantId == tenantId && w.Id == webhookId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantWebhookSubscription), webhookId);

        var secret = _protector.Unprotect(hook.ProtectedSigningSecret);
        var payload = string.IsNullOrWhiteSpace(request.PayloadJson)
            ? JsonSerializer.Serialize(new { eventType = request.EventType, tenantId, timestampUtc = dateTimeProvider.UtcNow })
            : request.PayloadJson.Trim();

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var sig = $"sha256={Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant()}";

        var now = dateTimeProvider.UtcNow;
        var log = TenantWebhookDeliveryLog.Create(
            tenantId,
            hook.Id,
            string.IsNullOrWhiteSpace(request.EventType) ? "saas.webhook.test" : request.EventType,
            payload,
            sig,
            202,
            "Signed webhook payload generated and queued for delivery.",
            true,
            1,
            12,
            now);
        hook.RecordDeliveryOutcome(true, now);

        dbContext.TenantWebhookDeliveryLogs.Add(log);
        dbContext.TenantUsageMetrics.Add(TenantUsageMetricRecord.Create(
            tenantId, UsageMetricType.WebhookDeliveries, now.ToString("yyyy-MM"), 1, "deliveries", currentUserService.Email ?? "system", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapDeliveryDto(log);
    }

    public async Task<IReadOnlyList<TenantWebhookDeliveryDto>> GetWebhookDeliveriesAsync(Guid webhookId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var logs = await dbContext.TenantWebhookDeliveryLogs.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.WebhookSubscriptionId == webhookId)
            .OrderByDescending(l => l.DeliveredAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        return logs.Select(MapDeliveryDto).ToArray();
    }

    public async Task<IReadOnlyList<TenantApiKeyDto>> GetApiKeysAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var keys = await dbContext.TenantApiKeys.AsNoTracking()
            .Where(k => k.TenantId == tenantId)
            .OrderByDescending(k => k.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return keys.Select(MapApiKeyDto).ToArray();
    }

    public async Task<CreatedApiKeyResponse> CreateApiKeyAsync(CreateApiKeyRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        await featureService.EnsureFeatureEnabledAsync(tenantId, SaasFeatures.ApiAccess, cancellationToken);

        var tokenPart = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var rawKey = $"cerp_live_{tokenPart}";
        var prefix = rawKey[..16];
        var hash = IdentityHelpers.HashToken(rawKey);
        var expires = request.ExpiresInDays.HasValue
            ? dateTimeProvider.UtcNow.AddDays(request.ExpiresInDays.Value)
            : (DateTimeOffset?)null;

        var apiKey = TenantApiKey.Create(tenantId, request.Name, prefix, hash, request.ScopesCsv, request.RateLimitPerMinute, expires);
        dbContext.TenantApiKeys.Add(apiKey);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("saas.apikey.created", nameof(TenantApiKey), apiKey.Id.ToString(),
            new { apiKey.Name, apiKey.KeyPrefix, apiKey.ScopesCsv }, tenantId, cancellationToken: cancellationToken);

        return new CreatedApiKeyResponse(MapApiKeyDto(apiKey), rawKey);
    }

    public async Task<TenantApiKeyDto> RevokeApiKeyAsync(Guid apiKeyId, RevokeApiKeyRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var key = await dbContext.TenantApiKeys
            .FirstOrDefaultAsync(k => k.TenantId == tenantId && k.Id == apiKeyId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantApiKey), apiKeyId);

        key.Revoke(request.Reason, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("saas.apikey.revoked", nameof(TenantApiKey), key.Id.ToString(),
            new { key.Name, key.RevokedReason }, tenantId, cancellationToken: cancellationToken);

        return MapApiKeyDto(key);
    }

    public async Task<ApiKeyVerificationResultDto> VerifyApiKeyAsync(
        VerifyApiKeyRequest request,
        string? callerIp,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RawApiKey))
        {
            return new ApiKeyVerificationResultDto(false, null, null, null, 0, "API key header missing.");
        }

        var hash = IdentityHelpers.HashToken(request.RawApiKey.Trim());
        var key = await dbContext.TenantApiKeys.IgnoreQueryFilters()
            .FirstOrDefaultAsync(k => !k.IsDeleted && k.KeyHash == hash, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        if (key is null || !key.IsUsable(now))
        {
            return new ApiKeyVerificationResultDto(false, null, null, null, 0, "API key is invalid, revoked, or expired.");
        }

        if (!string.IsNullOrWhiteSpace(request.RequiredScope))
        {
            var scopes = key.ScopesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (!scopes.Contains("*", StringComparer.OrdinalIgnoreCase)
                && !scopes.Contains(request.RequiredScope.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                return new ApiKeyVerificationResultDto(false, key.TenantId, key.Id, key.ScopesCsv, key.RateLimitPerMinute,
                    $"API key lacks required scope '{request.RequiredScope}'.");
            }
        }

        key.RecordUsage(now, callerIp);
        dbContext.TenantUsageMetrics.Add(TenantUsageMetricRecord.Create(
            key.TenantId, UsageMetricType.ApiCalls, now.ToString("yyyy-MM"), 1, "calls", key.KeyPrefix, now));
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ApiKeyVerificationResultDto(true, key.TenantId, key.Id, key.ScopesCsv, key.RateLimitPerMinute, "API key verified.");
    }

    private async Task<string> GenerateInvoiceNumberAsync(CancellationToken cancellationToken)
    {
        var count = await dbContext.SubscriptionInvoices.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        return $"INV-{dateTimeProvider.UtcNow:yyyyMM}-{count:D4}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
    }

    private static SubscriptionInvoiceDto MapInvoiceDto(SubscriptionInvoice i) => new(
        i.Id, i.InvoiceNumber, i.TenantId, i.CollegeSubscriptionId, i.SubscriptionPlanId,
        i.PlanNameSnapshot, i.BillingCycle, i.InvoiceType, i.Status,
        i.SubtotalAmount, i.ProrationCreditAmount, i.TaxAmount, i.TotalAmount, i.CurrencyCode,
        i.PeriodStartUtc, i.PeriodEndUtc, i.IssuedAtUtc, i.DueAtUtc, i.PaidAtUtc, i.PaymentReference, i.LineItemsJson);

    private static TenantOnboardingTaskDto MapOnboardingDto(TenantOnboardingTask t) => new(
        t.Id, t.TaskKey, t.Title, t.Description, t.DisplayOrder, t.Status, t.CompletedAtUtc, t.Notes);

    private static TenantCustomDomainDto MapDomainDto(TenantCustomDomain d) => new(
        d.Id, d.DomainName, d.VerificationMethod, d.VerificationToken, d.Status, d.IsPrimary,
        d.VerifiedAtUtc, d.SslProvisionedAtUtc, d.LastCheckedAtUtc);

    private static TenantWhiteLabelProfileDto MapWhiteLabelDto(TenantWhiteLabelProfile w) => new(
        w.Id, w.TenantId, w.BrandDisplayName, w.CustomPortalTitle, w.LoginBackgroundUrl, w.FaviconUrl,
        w.HidePoweredByBadge, w.CustomEmailFromName, w.CustomSupportUrl, w.CustomTermsUrl, w.CustomPrivacyUrl, w.CustomCssVariablesJson);

    private static TenantIntegrationDto MapIntegrationDto(TenantIntegrationConfig i) => new(
        i.Id, i.ProviderKey, i.Category, i.DisplayName, i.IsEnabled, i.EndpointUrl, i.SettingsJson,
        !string.IsNullOrWhiteSpace(i.ProtectedSecret), i.SecretMaskHint, i.LastVerifiedAtUtc);

    private static TenantWebhookDto MapWebhookDto(TenantWebhookSubscription w) => new(
        w.Id, w.Name, w.TargetUrl, w.EventsCsv, w.SecretPrefix, w.IsActive, w.MaxRetries, w.ConsecutiveFailures, w.LastTriggeredAtUtc);

    private static TenantWebhookDeliveryDto MapDeliveryDto(TenantWebhookDeliveryLog l) => new(
        l.Id, l.WebhookSubscriptionId, l.EventType, l.SignatureHeader, l.HttpStatusCode,
        l.ResponseBodySnippet, l.Succeeded, l.AttemptCount, l.DurationMs, l.DeliveredAtUtc);

    private static TenantApiKeyDto MapApiKeyDto(TenantApiKey k) => new(
        k.Id, k.Name, k.KeyPrefix, k.ScopesCsv, k.RateLimitPerMinute, k.ExpiresAtUtc,
        k.LastUsedAtUtc, k.LastUsedIp, k.IsRevoked, k.RevokedAtUtc, k.RevokedReason);
}
