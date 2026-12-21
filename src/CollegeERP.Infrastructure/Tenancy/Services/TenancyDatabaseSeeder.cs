using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class TenancyDatabaseSeeder(
    CollegeErpDbContext dbContext,
    ILogger<TenancyDatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var existingCodes = await dbContext.SubscriptionPlans
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);

        var existingSet = existingCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var defaultPlans = new[]
        {
            SubscriptionPlan.Create(
                code: "STARTER",
                name: "Starter Campus",
                description: "Essential single-campus ERP for emerging colleges with custom branding, library, parent portal, and data exports.",
                monthlyPrice: 14999m,
                annualPrice: 149990m,
                currencyCode: "INR",
                trialDays: 14,
                isPublic: true,
                isActive: true,
                sortOrder: 1,
                maxCampuses: 1,
                maxUsers: 75,
                maxStudents: 1500,
                maxFaculty: 120,
                maxStorageMb: 5120,
                features: SaasFeatures.StarterFeatures),

            SubscriptionPlan.Create(
                code: "GROWTH",
                name: "Growth Multi-Campus",
                description: "Full multi-campus operations, online fees, hostel, transport, placement cell, API access, and executive analytics.",
                monthlyPrice: 34999m,
                annualPrice: 349990m,
                currencyCode: "INR",
                trialDays: 14,
                isPublic: true,
                isActive: true,
                sortOrder: 2,
                maxCampuses: 5,
                maxUsers: 400,
                maxStudents: 10000,
                maxFaculty: 800,
                maxStorageMb: 25600,
                features: SaasFeatures.GrowthFeatures),

            SubscriptionPlan.Create(
                code: "ENTERPRISE",
                name: "Enterprise University Suite",
                description: "Unlimited-scale university group edition with custom domains, OIDC SSO, extended audit retention, and high quotas.",
                monthlyPrice: 79999m,
                annualPrice: 799990m,
                currencyCode: "INR",
                trialDays: 30,
                isPublic: true,
                isActive: true,
                sortOrder: 3,
                maxCampuses: 25,
                maxUsers: 2500,
                maxStudents: 50000,
                maxFaculty: 5000,
                maxStorageMb: 102400,
                features: SaasFeatures.EnterpriseFeatures)
        };

        var added = 0;
        foreach (var plan in defaultPlans)
        {
            if (!existingSet.Contains(plan.Code))
            {
                dbContext.SubscriptionPlans.Add(plan);
                added++;
            }
        }

        if (added > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} default SaaS subscription plans.", added);
        }
    }
}
