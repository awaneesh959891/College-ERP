using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Tenancy;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class MultiCollegeSaasEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public MultiCollegeSaasEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndSaasLifecycle_RegistrationApprovalPlansBrandingCampusesExportsAndDashboard_ShouldWork()
    {
        using var adminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(adminClient);

        var bootstrap = await adminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("saas.super@collegeerp.edu", "SaaS", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(adminClient);

        // Zero-college clean production portals & notification bell should return 200 empty states rather than 400
        (await adminClient.GetAsync("/api/v1/student-portal/dashboard")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await adminClient.GetAsync("/api/v1/parent-portal/dashboard")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await adminClient.GetAsync("/api/v1/notifications/unread-count")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await adminClient.GetAsync("/api/v1/notifications/inbox?take=15")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await adminClient.GetAsync("/api/v1/notifications/analytics")).StatusCode.ShouldBe(HttpStatusCode.OK);

        // 1. Public subscription plans & anonymous self-service college registration
        using var anonClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(anonClient);

        var publicPlans = await anonClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans/public", JsonOptions);
        publicPlans.ShouldNotBeNull();
        publicPlans.Count.ShouldBeGreaterThanOrEqualTo(3);
        publicPlans.All(p => p.CurrencyCode == "INR").ShouldBeTrue();

        var growthPlan = publicPlans.First(p => p.Code == "GROWTH");

        var selfRegRes = await anonClient.PostAsJsonAsync(
            "/api/v1/colleges/register",
            new RegisterCollegeRequest(
                "REG26",
                "self-registered-tech",
                "Self Registered Tech Institute",
                "SRTI",
                "Dean Carter",
                "dean@srti.edu",
                "+1-555-0200",
                "Austin",
                "TX",
                "USA",
                growthPlan.Id,
                BillingCycle.Annual),
            JsonOptions);
        selfRegRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var pendingCollege = await selfRegRes.Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions);
        pendingCollege.ShouldNotBeNull();
        pendingCollege.Status.ShouldBe(CollegeStatus.PendingApproval);

        // 2. Super Admin inspects SaaS dashboard (shows 1 pending approval), then approves & activates college
        var dashboardBefore = await adminClient.GetFromJsonAsync<SaasDashboardDto>("/api/v1/saas/dashboard", JsonOptions);
        dashboardBefore.ShouldNotBeNull();
        dashboardBefore.TotalColleges.ShouldBeGreaterThanOrEqualTo(1);
        dashboardBefore.PendingApprovals.ShouldBeGreaterThanOrEqualTo(1);

        var approveRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/colleges/{pendingCollege.Id}/approve",
            new ApproveCollegeRequest(ActivateImmediately: true),
            JsonOptions);
        approveRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var activeCollege = await approveRes.Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions);
        activeCollege!.Status.ShouldBe(CollegeStatus.Active);

        // Platform Super Admin can access /api/v1/colleges/current via X-Target-College-Id
        adminClient.DefaultRequestHeaders.Remove("X-Target-College-Id");
        adminClient.DefaultRequestHeaders.Add("X-Target-College-Id", activeCollege.Id.ToString());
        var workspaceCol = await adminClient.GetFromJsonAsync<CollegeDetailDto>("/api/v1/colleges/current", JsonOptions);
        workspaceCol.ShouldNotBeNull();
        workspaceCol.Id.ShouldBe(activeCollege.Id);
        adminClient.DefaultRequestHeaders.Remove("X-Target-College-Id");

        // 3. Multi-campus CRUD (allowed on Growth plan!)
        var addCampusRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/colleges/{activeCollege.Id}/campuses",
            new CreateCampusRequest("WEST", "West Engineering Campus", "400 West Rd", "Austin", "TX", "USA", "78701", null, "west@srti.edu", 1200, false),
            JsonOptions);
        addCampusRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var westCampus = await addCampusRes.Content.ReadFromJsonAsync<CampusDto>(JsonOptions);
        westCampus.ShouldNotBeNull();

        // 4. Branding, Logo Upload, Academic Config & Custom Settings
        var brandingRes = await adminClient.PutAsJsonAsync(
            $"/api/v1/colleges/{activeCollege.Id}/branding",
            new UpdateCollegeBrandingRequest("#1d4ed8", "#0ea5e9", "#f59e0b", "dark", null, "Clean blue theme"),
            JsonOptions);
        brandingRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var logoContent = new MultipartFormDataContent();
        var pngBytes = Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg' width='32' height='32'></svg>");
        var fileContent = new ByteArrayContent(pngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/svg+xml");
        logoContent.Add(fileContent, "file", "srti-logo.svg");

        var uploadLogoRes = await adminClient.PostAsync($"/api/v1/colleges/{activeCollege.Id}/logo", logoContent);
        uploadLogoRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var fetchLogoRes = await adminClient.GetAsync($"/api/v1/colleges/{activeCollege.Id}/logo");
        fetchLogoRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var acadRes = await adminClient.PutAsJsonAsync(
            $"/api/v1/colleges/{activeCollege.Id}/academic-config",
            new UpdateAcademicConfigRequest("September", "2026-2027", AcademicSystemType.Semester, GradingScaleType.Gpa4, 80.0m, "America/Chicago", "USD", "en-US"),
            JsonOptions);
        acadRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 5. Subscription lifecycle transition (Activate) & Feature override
        var lifeRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/subscriptions/colleges/{activeCollege.Id}/lifecycle",
            new SubscriptionLifecycleRequest("Activate", null, "Paid via wire"),
            JsonOptions);
        lifeRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var activeSub = await lifeRes.Content.ReadFromJsonAsync<CollegeSubscriptionDto>(JsonOptions);
        activeSub!.Status.ShouldBe(SubscriptionStatus.Active);

        var overrideRes = await adminClient.PutAsJsonAsync(
            $"/api/v1/subscriptions/colleges/{activeCollege.Id}/features",
            new SetFeatureOverridesRequest([new FeatureOverrideItemRequest(SaasFeatures.CustomDomain, true, "Enterprise trial add-on")]),
            JsonOptions);
        overrideRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 5b. Verify authenticated entitlements endpoint reflects plan + overrides & platform scope
        var platformEntitlements = await adminClient.GetFromJsonAsync<TenantEntitlementsDto>("/api/v1/subscriptions/entitlements", JsonOptions);
        platformEntitlements.ShouldNotBeNull();
        platformEntitlements.IsPlatformScope.ShouldBeTrue();
        platformEntitlements.PlanCode.ShouldBe("PLATFORM");

        var collegeEntitlements = await adminClient.GetFromJsonAsync<TenantEntitlementsDto>(
            $"/api/v1/subscriptions/entitlements?collegeId={activeCollege.Id}",
            JsonOptions);
        collegeEntitlements.ShouldNotBeNull();
        collegeEntitlements.CollegeId.ShouldBe(activeCollege.Id);
        collegeEntitlements.EffectiveFeatures[SaasFeatures.CustomDomain].ShouldBeTrue();

        // 6. Export tenant ZIP and verify archive contains real college JSON files
        var exportRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/colleges/{activeCollege.Id}/exports",
            new CreateTenantDataExportRequest("all"),
            JsonOptions);
        exportRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var exportDto = await exportRes.Content.ReadFromJsonAsync<TenantDataExportDto>(JsonOptions);

        var zipRes = await adminClient.GetAsync($"/api/v1/colleges/{activeCollege.Id}/exports/{exportDto!.Id}/download");
        zipRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var zipStream = await zipRes.Content.ReadAsStreamAsync();
        using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read);
        zip.Entries.Select(e => e.Name).ShouldContain("college-profile.json");
        zip.Entries.Select(e => e.Name).ShouldContain("campuses.json");

        // 7. Tenant Audit Logs & Dashboard MRR reflection
        var tenantAudits = await adminClient.GetFromJsonAsync<PagedResponse<AuditLogDto>>(
            $"/api/v1/colleges/{activeCollege.Id}/audit-logs?pageNumber=1&pageSize=20",
            JsonOptions);
        tenantAudits.ShouldNotBeNull();
        tenantAudits.TotalCount.ShouldBeGreaterThanOrEqualTo(3);

        var dashboardAfter = await adminClient.GetFromJsonAsync<SaasDashboardDto>("/api/v1/saas/dashboard", JsonOptions);
        dashboardAfter!.ActiveColleges.ShouldBeGreaterThanOrEqualTo(1);
        dashboardAfter.EstimatedMonthlyRecurringRevenue.ShouldBeGreaterThan(0m);
    }

    private static async Task RefreshCsrfHeaderAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/api/v1/auth/csrf-token");
        resp.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        if (resp.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var cookie in setCookies)
            {
                if (cookie.StartsWith("XSRF-TOKEN=", StringComparison.OrdinalIgnoreCase))
                {
                    var raw = cookie.Split(';')[0]["XSRF-TOKEN=".Length..];
                    var token = Uri.UnescapeDataString(raw);
                    client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
                    client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
                    return;
                }
            }
        }
    }
}
