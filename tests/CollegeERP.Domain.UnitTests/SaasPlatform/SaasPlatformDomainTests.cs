using CollegeERP.Domain.SaasPlatform;
using CollegeERP.Domain.Tenancy;
using Xunit;

namespace CollegeERP.Domain.UnitTests.SaasPlatform;

public sealed class SaasPlatformDomainTests
{
    [Fact]
    public void FeatureFlag_EvaluatesDeterministicallyByTenantPlanAndAllowBlockLists()
    {
        var tenantId = Guid.NewGuid();
        var flag = PlatformFeatureFlag.Create(
            "beta_ai_grader",
            "AI Auto Grader",
            "LLM grading assistant",
            "Academics",
            isEnabledGlobally: true,
            rolloutPercentage: 100,
            allowedPlanCodesCsv: "GROWTH,ENTERPRISE",
            allowedTenantIdsCsv: null,
            blockedTenantIdsCsv: null);

        Assert.False(flag.EvaluateForTenant(tenantId, "STARTER"));
        Assert.True(flag.EvaluateForTenant(tenantId, "GROWTH"));

        // Blocked list always overrides
        flag.Update(
            flag.Name, flag.Description, flag.Category, true, 100,
            "GROWTH,ENTERPRISE", tenantId.ToString(), tenantId.ToString());
        Assert.False(flag.EvaluateForTenant(tenantId, "ENTERPRISE"));

        // Rollout percentage must be deterministic across repeated evaluations
        var partial = PlatformFeatureFlag.Create("partial_flag", "Partial", "Half rollout", "UI", true, 50, null, null, null);
        Assert.Equal(partial.EvaluateForTenant(tenantId, null), partial.EvaluateForTenant(tenantId, null));
    }

    [Fact]
    public void InvoiceAndApiKey_EnforceStatusTransitionsAndExpiration()
    {
        var now = DateTimeOffset.UtcNow;
        var tenantId = Guid.NewGuid();

        var inv = SubscriptionInvoice.Create(
            tenantId,
            "INV-202612-0001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Growth",
            BillingCycle.Monthly,
            SubscriptionInvoiceType.UpgradeProration,
            199m,
            49m,
            15m,
            "USD",
            now,
            now.AddMonths(1),
            now,
            now.AddDays(14),
            "[]");

        Assert.Equal(165m, inv.TotalAmount);
        Assert.Equal(SubscriptionInvoiceStatus.Issued, inv.Status);

        inv.MarkPaid("TXN-9981", now);
        Assert.Equal(SubscriptionInvoiceStatus.Paid, inv.Status);
        Assert.Throws<InvalidOperationException>(() => inv.Void());

        var apiKey = TenantApiKey.Create(tenantId, "SIS Sync", "cerp_live_abc", "hash123", "students.read", 250, now.AddDays(30));
        Assert.True(apiKey.IsUsable(now));
        Assert.False(apiKey.IsUsable(now.AddDays(31)));

        apiKey.Revoke("Rotated", now);
        Assert.False(apiKey.IsUsable(now));
    }

    [Fact]
    public void MaintenanceConfigAndDomain_EvaluateScheduleAndVerificationCleanly()
    {
        var now = DateTimeOffset.UtcNow;
        var maint = PlatformMaintenanceConfiguration.CreateDefault();
        Assert.False(maint.IsActiveAt(now));

        maint.Update(true, "DB Upgrade", "Upgrading SQL cluster", now.AddMinutes(-10), now.AddMinutes(30), true, null, "super@collegeerp.edu");
        Assert.True(maint.IsActiveAt(now));
        Assert.False(maint.IsActiveAt(now.AddHours(1)));

        var domain = TenantCustomDomain.Create(Guid.NewGuid(), "Erp.Alpha.Edu", "DNS_TXT", "token-123", true);
        Assert.Equal("erp.alpha.edu", domain.DomainName);
        Assert.Equal(CustomDomainStatus.PendingVerification, domain.Status);

        domain.MarkVerifiedAndActivateSsl(now);
        Assert.Equal(CustomDomainStatus.SslActive, domain.Status);
        Assert.NotNull(domain.SslProvisionedAtUtc);
    }
}
