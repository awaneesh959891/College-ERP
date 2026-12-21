using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests;

public sealed class TenancyDomainTests
{
    [Fact]
    public void College_ShouldTrackRegistrationApprovalSuspensionAndResume()
    {
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var college = College.Register(
            id,
            "mit26",
            "mit-tech",
            "MIT Tech College",
            "MITT",
            "Dr. Alice",
            "alice@mitt.edu",
            "+1-555-0100",
            "Boston",
            "MA",
            "USA",
            startAsOnboarding: false);

        college.TenantId.ShouldBe(id);
        college.Code.ShouldBe("MIT26");
        college.Slug.ShouldBe("mit-tech");
        college.Status.ShouldBe(CollegeStatus.PendingApproval);
        college.OnboardingStep.ShouldBe(1);

        college.Approve(now, "superadmin@collegeerp.edu", activateImmediately: true);
        college.Status.ShouldBe(CollegeStatus.Active);
        college.OnboardingStep.ShouldBe(5);

        college.Suspend(now.AddHours(1), "Invoice overdue");
        college.Status.ShouldBe(CollegeStatus.Suspended);
        college.SuspensionReason.ShouldBe("Invoice overdue");

        college.Resume();
        college.Status.ShouldBe(CollegeStatus.Active);
        college.SuspensionReason.ShouldBeNull();
    }

    [Fact]
    public void SubscriptionPlan_AndCollegeSubscription_ShouldManageFeaturesAndLifecycle()
    {
        var now = DateTimeOffset.UtcNow;
        var plan = SubscriptionPlan.Create(
            "growth",
            "Growth",
            "Multi-campus tier",
            499m,
            4990m,
            "USD",
            trialDays: 14,
            isPublic: true,
            isActive: true,
            sortOrder: 2,
            maxCampuses: 5,
            maxUsers: 400,
            maxStudents: 10000,
            maxFaculty: 800,
            maxStorageMb: 25600,
            features: SaasFeatures.GrowthFeatures);

        plan.GetFeatures().ShouldContain(SaasFeatures.MultiCampus);
        plan.GetFeatures().ShouldNotContain(SaasFeatures.CustomDomain);

        var collegeId = Guid.NewGuid();
        var sub = CollegeSubscription.Create(collegeId, plan, BillingCycle.Annual, startTrial: true, autoRenew: true, now);
        sub.TenantId.ShouldBe(collegeId);
        sub.Status.ShouldBe(SubscriptionStatus.Trial);
        sub.UnitPriceSnapshot.ShouldBe(4990m);
        sub.AllowsPlatformUsage(now).ShouldBeTrue();

        sub.Activate(now.AddDays(1));
        sub.Status.ShouldBe(SubscriptionStatus.Active);
        sub.CurrentPeriodEndUtc.ShouldBeGreaterThan(now.AddDays(300));

        sub.Suspend("Non-payment");
        sub.Status.ShouldBe(SubscriptionStatus.Suspended);
        sub.AllowsPlatformUsage(now).ShouldBeFalse();
    }

    [Fact]
    public void Permissions_ShouldIncludePhase3PlatformAndTenantGrants()
    {
        var superAdmin = Permissions.GetDefaultPermissionsForRole(SystemRoles.PlatformSuperAdmin);
        var owner = Permissions.GetDefaultPermissionsForRole(SystemRoles.CollegeOwner);
        var admin = Permissions.GetDefaultPermissionsForRole(SystemRoles.CollegeAdmin);

        superAdmin.ShouldContain(Permissions.Colleges.Approve);
        superAdmin.ShouldContain(Permissions.Subscriptions.Manage);
        owner.ShouldContain(Permissions.Tenant.ExportManage);
        owner.ShouldNotContain(Permissions.Colleges.Approve);
        admin.ShouldContain(Permissions.Tenant.ProfileManage);
        admin.ShouldContain(Permissions.Tenant.SettingsManage);
    }
}
