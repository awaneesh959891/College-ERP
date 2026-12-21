using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class TenantIsolationSuiteTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public TenantIsolationSuiteTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task MultiLayerTenantIsolation_QueriesCommandsStorageCacheJobsExportsAndSuspension_ShouldEnforceStrictBoundaries()
    {
        using var adminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        await RefreshCsrfHeaderAsync(adminClient);
        var bootstrapRes = await adminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("isolation.admin@collegeerp.edu", "Super", "Admin", "SuperStrong!2026"));
        bootstrapRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(adminClient);

        var plans = await adminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        plans.ShouldNotBeNull();
        var starterPlan = plans.First(p => p.Code == "STARTER");

        // Provision Tenant A & Tenant B
        var createARes = await adminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "ISOLA",
                "isolation-college-a",
                "Isolation College A",
                "ICA",
                "Owner A",
                "owner.a@isola.edu",
                null,
                "CityA",
                null,
                "USA",
                starterPlan.Id,
                BillingCycle.Monthly,
                StartTrial: true,
                ActivateImmediately: true,
                AssignOwnerFirstName: "Owner",
                AssignOwnerLastName: "Alpha",
                AssignOwnerEmail: "owner.a@isola.edu"),
            JsonOptions);
        createARes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var collegeA = await createARes.Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions);
        collegeA.ShouldNotBeNull();

        var createBRes = await adminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "ISOLB",
                "isolation-college-b",
                "Isolation College B",
                "ICB",
                "Owner B",
                "owner.b@isolb.edu",
                null,
                "CityB",
                null,
                "USA",
                starterPlan.Id,
                BillingCycle.Monthly,
                StartTrial: true,
                ActivateImmediately: true,
                AssignOwnerFirstName: "Owner",
                AssignOwnerLastName: "Beta",
                AssignOwnerEmail: "owner.b@isolb.edu"),
            JsonOptions);
        createBRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var collegeB = await createBRes.Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions);
        collegeB.ShouldNotBeNull();

        // Activate Owner A & Owner B invitations and sign in
        var clientA = await ActivateAndLoginTenantUserAsync("owner.a@isola.edu", "OwnerAlpha!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("owner.b@isolb.edu", "OwnerBeta!2026");

        // 1. Authorization & Command Isolation: Client A cannot read/mutate College B even with explicit route/TenantId
        var spoofRead = await clientA.GetAsync($"/api/v1/colleges/{collegeB.Id}");
        spoofRead.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var spoofCampusWrite = await clientA.PostAsJsonAsync(
            $"/api/v1/colleges/{collegeB.Id}/campuses",
            new CreateCampusRequest("HACK", "Hacked Campus", null, null, null, null, null, null, null, 100, false),
            JsonOptions);
        spoofCampusWrite.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var spoofSetting = await clientA.PutAsJsonAsync(
            $"/api/v1/colleges/{collegeB.Id}/settings",
            new UpsertCollegeSettingRequest("Security", "SpoofedKey", "BadValue"),
            JsonOptions);
        spoofSetting.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var spoofDirectory = await clientA.GetAsync("/api/v1/colleges?pageNumber=1&pageSize=20");
        spoofDirectory.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 2. Client A writes its own secret setting & Client B cannot see it
        var ownSetting = await clientA.PutAsJsonAsync(
            $"/api/v1/colleges/{collegeA.Id}/settings",
            new UpsertCollegeSettingRequest("Finance", "BankKey", "TenantA-Only", "string", null, false),
            JsonOptions);
        ownSetting.StatusCode.ShouldBe(HttpStatusCode.OK);

        var settingsB = await clientB.GetFromJsonAsync<List<CollegeSettingDto>>($"/api/v1/colleges/{collegeB.Id}/settings", JsonOptions);
        settingsB.ShouldNotBeNull();
        settingsB.ShouldNotContain(s => s.Key == "BankKey");

        // 3. Subscription Feature Gate & Usage Limit Isolation: Starter has max 1 campus & no multi_campus
        var secondCampusOnStarter = await clientA.PostAsJsonAsync(
            $"/api/v1/colleges/{collegeA.Id}/campuses",
            new CreateCampusRequest("NORTH", "North Annex", null, null, null, null, null, null, null, 500, false),
            JsonOptions);
        secondCampusOnStarter.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 4. Service-layer Isolation: DbContext Global Query Filter, Cache Keys, File Storage & Worker Execution Scope
        using (var scope = _factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var tenantScope = sp.GetRequiredService<ITenantExecutionScope>();
            var db = sp.GetRequiredService<CollegeErpDbContext>();
            var cache = sp.GetRequiredService<ITenantCacheService>();
            var storage = sp.GetRequiredService<ITenantFileStorageService>();

            // Cache keys are strictly namespaced and isolated across tenants
            var keyA = cache.BuildTenantKey(collegeA.Id, "report-summary");
            var keyB = cache.BuildTenantKey(collegeB.Id, "report-summary");
            keyA.ShouldNotBe(keyB);

            using (tenantScope.BeginTenantScope(collegeA.Id, collegeA.Slug))
            {
                await cache.SetAsync(collegeA.Id, "secret-metric", "AlphaSecret");

                // Global Query Filter returns ONLY Tenant A settings & campuses
                var scopedSettings = await db.CollegeSettings.ToListAsync();
                scopedSettings.ShouldAllBe(s => s.TenantId == collegeA.Id);

                // Cross-tenant cache access throws TenantIsolationException
                await Should.ThrowAsync<TenantIsolationException>(() =>
                    cache.GetAsync<string>(collegeB.Id, "secret-metric"));

                // File storage isolation + path traversal protection
                await using var ms = new MemoryStream(Encoding.UTF8.GetBytes("tenant-a-logo"));
                var storedA = await storage.SaveAsync(collegeA.Id, "branding", "logo.png", "image/png", ms);

                await Should.ThrowAsync<TenantIsolationException>(() =>
                    storage.OpenReadAsync(collegeB.Id, storedA.StorageKey));

                await Should.ThrowAsync<TenantIsolationException>(() =>
                    storage.OpenReadAsync(collegeA.Id, $"tenants/{collegeB.Id:N}/branding/other.png"));

                await Should.ThrowAsync<TenantIsolationException>(() =>
                    storage.OpenReadAsync(collegeA.Id, $"tenants/{collegeA.Id:N}/../../etc/passwd"));

                await storage.DeleteAsync(collegeA.Id, storedA.StorageKey);
            }

            // Inside Tenant B scope, Tenant A's cache entry does not leak and Tenant B cannot access Tenant A DB rows
            using (tenantScope.BeginTenantScope(collegeB.Id, collegeB.Slug))
            {
                var leaked = await cache.GetAsync<string>(collegeB.Id, "secret-metric");
                leaked.ShouldBeNull();

                var bCampuses = await db.Campuses.ToListAsync();
                bCampuses.ShouldAllBe(c => c.TenantId == collegeB.Id);
            }
        }

        // 5. Data Export Isolation: Export ZIP generated by College A cannot be downloaded by College B
        var exportRes = await clientA.PostAsJsonAsync(
            $"/api/v1/colleges/{collegeA.Id}/exports",
            new CreateTenantDataExportRequest("all"),
            JsonOptions);
        exportRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var exportDto = await exportRes.Content.ReadFromJsonAsync<TenantDataExportDto>(JsonOptions);
        exportDto.ShouldNotBeNull();

        var crossTenantExportDownload = await clientB.GetAsync($"/api/v1/colleges/{collegeA.Id}/exports/{exportDto.Id}/download");
        crossTenantExportDownload.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 6. Tenant Suspension immediately revokes active sessions and blocks further authenticated calls
        var suspendRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/colleges/{collegeB.Id}/suspend",
            new SuspendCollegeRequest("Compliance review hold"));
        suspendRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var clientBAfterSuspend = await clientB.GetAsync("/api/v1/colleges/current");
        clientBAfterSuspend.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<HttpClient> ActivateAndLoginTenantUserAsync(string email, string password)
    {
        string rawToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.IgnoreQueryFilters().FirstAsync(i => i.Email == email);
            rawToken = $"invite-{email}";
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!
                .SetValue(inv, IdentityHelpers.HashToken(rawToken));
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(client);

        var acceptRes = await client.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(rawToken, "Tenant", "Owner", password));
        acceptRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var loginRes = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password));
        loginRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        await RefreshCsrfHeaderAsync(client);

        return client;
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
