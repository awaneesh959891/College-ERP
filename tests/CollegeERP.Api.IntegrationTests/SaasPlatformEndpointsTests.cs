using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.SaasPlatform.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.SaasPlatform;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class SaasPlatformEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public SaasPlatformEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AdvancedSaasPlatform_EnforcesEntitlementsDowngradeQuotasMaintenanceBillingWebhooksApiKeysOffboardingAndIsolation()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("saas18.super@collegeerp.edu", "PhaseEighteen", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = (await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions))!;
        var starterPlan = plans.First(p => p.Code == "STARTER");
        var growthPlan = plans.First(p => p.Code == "GROWTH");
        var enterprisePlan = plans.First(p => p.Code == "ENTERPRISE");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "SAAS18A", "saas18-alpha", "Crestview University", "CRU",
                "Alpha Owner", "owner.saas18a@alpha.edu", null, "Chicago", "IL", "USA",
                starterPlan.Id, BillingCycle.Monthly, true, true,
                "Alpha", "Owner", "owner.saas18a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "SAAS18B", "saas18-beta", "Bayview Polytechnic", "BVP",
                "Beta Owner", "owner.saas18b@beta.edu", null, "Miami", "FL", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.saas18b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        using var alphaClient = await ActivateAndLoginTenantUserAsync("owner.saas18a@alpha.edu", "AlphaOwner!2026");
        using var betaClient = await ActivateAndLoginTenantUserAsync("owner.saas18b@beta.edu", "BetaOwner!2026");

        // 1. Entitlement Enforcement on Starter plan: API Access & Custom Domain must return 403 Forbidden
        var blockedKey = await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/api-keys",
            new CreateApiKeyRequest(null, "Blocked Starter Key", "students.read", 60, 30));
        blockedKey.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var blockedDomain = await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/domains",
            new AddCustomDomainRequest(null, "erp.crestview.edu", "DNS_TXT", true));
        blockedDomain.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 2. Onboarding automation runs cleanly on Starter
        var autoRes = await (await alphaClient.PostAsJsonAsync("/api/v1/saas/commercial/onboarding/automate", new { }))
            .Content.ReadFromJsonAsync<OnboardingAutomationResultDto>(JsonOptions);
        autoRes!.TasksCompleted.ShouldBeGreaterThanOrEqualTo(5);

        // 3. Upgrade Starter -> Growth generates Upgrade invoice and unlocks Webhooks, Integrations, WhiteLabel, API Keys
        var upgradeToGrowth = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/subscription/change-plan",
            new ChangeSubscriptionPlanRequest(null, growthPlan.Id, BillingCycle.Monthly, true, true, "Upgrade to Growth")))
            .Content.ReadFromJsonAsync<SubscriptionPlanChangeResultDto>(JsonOptions);
        upgradeToGrowth!.ChangeType.ShouldBe("Upgrade");
        upgradeToGrowth.NewPlanCode.ShouldBe("GROWTH");
        upgradeToGrowth.Invoice.ShouldNotBeNull();

        var payInvRes = await alphaClient.PostAsJsonAsync(
            $"/api/v1/saas/commercial/invoices/{upgradeToGrowth.Invoice!.Id}/pay",
            new PayInvoiceRequest(null, "STRIPE-CH-9001"));
        payInvRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var paidInv = await payInvRes.Content.ReadFromJsonAsync<SubscriptionInvoiceDto>(JsonOptions);
        paidInv!.Status.ShouldBe(SubscriptionInvoiceStatus.Paid);

        var renewInv = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/subscription/renew",
            new RenewSubscriptionRequest(null, true, "AUTO-RENEW-2027")))
            .Content.ReadFromJsonAsync<SubscriptionInvoiceDto>(JsonOptions);
        renewInv!.InvoiceType.ShouldBe(SubscriptionInvoiceType.Renewal);

        // 4. Add a second campus under Growth, then attempt Downgrade to Starter (MaxCampuses=1) -> must be 409 Conflict!
        (await alphaClient.PostAsJsonAsync(
            $"/api/v1/colleges/{collegeA.Id}/campuses",
            new CreateCampusRequest("NORTH18", "North Annex", null, "Chicago", "IL", "USA", null, null, null, 500, false))).StatusCode.ShouldBe(HttpStatusCode.Created);

        var blockedDowngrade = await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/subscription/change-plan",
            new ChangeSubscriptionPlanRequest(null, starterPlan.Id, BillingCycle.Monthly, true, true, "Attempt unsafe downgrade"));
        blockedDowngrade.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // 5. Upgrade to Enterprise -> unlocks Custom Domain & SSL Verification + White-Label + Integrations + Webhooks + API Keys
        var upgradeToEnt = await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/subscription/change-plan",
            new ChangeSubscriptionPlanRequest(null, enterprisePlan.Id, BillingCycle.Annual, true, true, "Upgrade to Enterprise"));
        upgradeToEnt.StatusCode.ShouldBe(HttpStatusCode.OK);

        var domain = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/domains",
            new AddCustomDomainRequest(null, "portal.crestview18.edu", "DNS_TXT", true)))
            .Content.ReadFromJsonAsync<TenantCustomDomainDto>(JsonOptions);
        domain!.Status.ShouldBe(CustomDomainStatus.PendingVerification);

        var verifiedDomain = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/saas/commercial/domains/{domain.Id}/verify", new { }))
            .Content.ReadFromJsonAsync<TenantCustomDomainDto>(JsonOptions);
        verifiedDomain!.Status.ShouldBe(CustomDomainStatus.SslActive);

        var wlRes = await alphaClient.PutAsJsonAsync(
            "/api/v1/saas/commercial/white-label",
            new UpdateWhiteLabelRequest(null, "Crestview WhiteLabel", "Crestview Portal", null, null, true, "Crestview Registrar", null, null, null, "{}"));
        wlRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var integration = await (await alphaClient.PutAsJsonAsync(
            "/api/v1/saas/commercial/integrations",
            new UpsertTenantIntegrationRequest(null, "stripe", "Payments", "Stripe Institutional", true, "https://api.stripe.com", "{}", "sk_test_supersecret_9876")))
            .Content.ReadFromJsonAsync<TenantIntegrationDto>(JsonOptions);
        integration!.HasSecret.ShouldBeTrue();
        integration.SecretMaskHint.ShouldBe("••••9876");

        var createdWebhook = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/webhooks",
            new UpsertWebhookRequest(null, "Admissions CRM Sync", "https://crm.crestview18.edu/hooks", "admission.enrolled,invoice.paid", true, 3)))
            .Content.ReadFromJsonAsync<CreatedWebhookResponse>(JsonOptions);
        createdWebhook!.PlaintextSigningSecret.ShouldStartWith("whsec_");

        var delivery = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/saas/commercial/webhooks/{createdWebhook.Webhook.Id}/test",
            new DispatchWebhookTestRequest(null, "admission.enrolled", "{\"student\":\"CRU-1\"}")))
            .Content.ReadFromJsonAsync<TenantWebhookDeliveryDto>(JsonOptions);
        delivery!.Succeeded.ShouldBeTrue();
        delivery.SignatureHeader.ShouldStartWith("sha256=");

        var createdKey = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/api-keys",
            new CreateApiKeyRequest(null, "BI Warehouse", "students.read,metering.read", 240, 365)))
            .Content.ReadFromJsonAsync<CreatedApiKeyResponse>(JsonOptions);
        createdKey!.RawApiKey.ShouldStartWith("cerp_live_");

        var verifyKeyRes = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/api-keys/verify",
            new VerifyApiKeyRequest(createdKey.RawApiKey, "students.read")))
            .Content.ReadFromJsonAsync<ApiKeyVerificationResultDto>(JsonOptions);
        verifyKeyRes!.IsValid.ShouldBeTrue();
        verifyKeyRes.TenantId.ShouldBe(collegeA.Id);

        var metering = await alphaClient.GetFromJsonAsync<TenantMeteringSummaryDto>("/api/v1/saas/commercial/metering", JsonOptions);
        metering!.CurrentPeriodMetrics.ShouldContain(m => m.MetricType == UsageMetricType.ApiCalls && m.TotalQuantity >= 1);
        metering.CurrentPeriodMetrics.ShouldContain(m => m.MetricType == UsageMetricType.WebhookDeliveries && m.TotalQuantity >= 1);

        // 6. Platform Announcements, Feature Flags, Audit Dashboard & Cross-Tenant Support Tickets
        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/saas/platform/announcements",
            new UpsertPlatformAnnouncementRequest("v18 Enterprise Release", "HMAC Webhooks and API Keys live.", AnnouncementSeverity.Release, "ENTERPRISE", DateTimeOffset.UtcNow.AddMinutes(-5), null, true, true, null, null)))
            .StatusCode.ShouldBe(HttpStatusCode.Created);

        var activeAnns = await alphaClient.GetFromJsonAsync<List<PlatformAnnouncementDto>>("/api/v1/saas/platform/announcements/active", JsonOptions);
        activeAnns!.ShouldContain(a => a.Title == "v18 Enterprise Release");

        await superAdminClient.PutAsJsonAsync(
            "/api/v1/saas/platform/feature-flags",
            new UpsertPlatformFeatureFlagRequest("enterprise_copilot", "Enterprise Copilot", "Rollout test", "AI", true, 100, "ENTERPRISE", null, null));
        var flagEval = await alphaClient.GetFromJsonAsync<FeatureFlagEvaluationDto>("/api/v1/saas/platform/feature-flags/enterprise_copilot/evaluate", JsonOptions);
        flagEval!.IsEnabled.ShouldBeTrue();

        var ticket = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/platform/tickets",
            new CreateSaasTicketRequest(null, "Need IP allowlist adjustment", SaasTicketCategory.Security, SaasTicketPriority.High, "Please add our VPN CIDR.")))
            .Content.ReadFromJsonAsync<SaasSupportTicketDetailDto>(JsonOptions);
        await superAdminClient.PostAsJsonAsync(
            $"/api/v1/saas/platform/tickets/{ticket!.Ticket.Id}/messages",
            new AddTicketMessageRequest(null, "Internal engineering verification passed.", IsInternalNote: true));

        // Tenant MUST NOT see internal platform notes
        var tenantTicketView = await alphaClient.GetFromJsonAsync<SaasSupportTicketDetailDto>($"/api/v1/saas/platform/tickets/{ticket.Ticket.Id}", JsonOptions);
        tenantTicketView!.Messages.ShouldNotContain(m => m.IsInternalNote);

        // Strict Tenant Isolation: Beta cannot view Alpha invoices, tickets, or API keys
        var betaInvoices = await betaClient.GetFromJsonAsync<List<SubscriptionInvoiceDto>>("/api/v1/saas/commercial/invoices", JsonOptions);
        betaInvoices!.ShouldNotContain(i => i.Id == paidInv.Id);
        (await betaClient.GetAsync($"/api/v1/saas/platform/tickets/{ticket.Ticket.Id}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Audit Dashboard aggregates events across tenants
        var auditDash = await superAdminClient.GetFromJsonAsync<PlatformAuditDashboardDto>("/api/v1/saas/platform/audit-dashboard", JsonOptions);
        auditDash!.TotalEventsLast30Days.ShouldBeGreaterThan(0);

        // 7. Real Maintenance Mode Middleware: Tenant gets 503 while Super Admin keeps 200
        (await superAdminClient.PutAsJsonAsync(
            "/api/v1/saas/platform/maintenance",
            new UpdateMaintenanceModeRequest(true, "Planned Upgrade", "Upgrading platform nodes", null, null, true, null))).StatusCode.ShouldBe(HttpStatusCode.OK);

        var maintTenantReq = await alphaClient.GetAsync("/api/v1/saas/commercial/invoices");
        maintTenantReq.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);

        var maintAdminReq = await superAdminClient.GetAsync("/api/v1/saas/platform/audit-dashboard");
        maintAdminReq.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Disable Maintenance Mode
        (await superAdminClient.PutAsJsonAsync(
            "/api/v1/saas/platform/maintenance",
            new UpdateMaintenanceModeRequest(false, "Normal", "Operational", null, null, true, null))).StatusCode.ShouldBe(HttpStatusCode.OK);

        // 8. Tenant Offboarding execution: final export + subscription cancelled + API key revoked + webhook disabled
        var offboardReq = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/saas/platform/offboarding",
            new CreateOffboardingRequest(null, "Consolidating onto sister campus.", 14)))
            .Content.ReadFromJsonAsync<TenantOffboardingRequestDto>(JsonOptions);

        var executed = await (await superAdminClient.PostAsJsonAsync(
            $"/api/v1/saas/platform/offboarding/{offboardReq!.Id}/execute",
            new ExecuteOffboardingRequest("Final archive verified and tenant deactivated.")))
            .Content.ReadFromJsonAsync<TenantOffboardingRequestDto>(JsonOptions);
        executed!.Status.ShouldBe(OffboardingStatus.Deactivated);
        executed.SubscriptionCancelled.ShouldBeTrue();
        executed.ApiKeysRevoked.ShouldBeTrue();
        executed.WebhooksDisabled.ShouldBeTrue();
        executed.FinalDataExportId.ShouldNotBeNull();

        // Revoked API key must now fail verification
        var postOffboardKeyCheck = await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/saas/commercial/api-keys/verify",
            new VerifyApiKeyRequest(createdKey.RawApiKey, "students.read")))
            .Content.ReadFromJsonAsync<ApiKeyVerificationResultDto>(JsonOptions);
        postOffboardKeyCheck!.IsValid.ShouldBeFalse();
    }

    private async Task<HttpClient> ActivateAndLoginTenantUserAsync(string email, string password)
    {
        string rawToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.IgnoreQueryFilters()
                .Where(i => i.Email == email && i.AcceptedAtUtc == null && i.RevokedAtUtc == null)
                .OrderByDescending(i => i.CreatedAtUtc)
                .FirstAsync();

            rawToken = Guid.NewGuid().ToString("N");
            var hash = CollegeERP.Infrastructure.Identity.Services.IdentityHelpers.HashToken(rawToken);
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!.SetValue(inv, hash);
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(client);

        var acceptRes = await client.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(rawToken, "User", "Account", password));
        acceptRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var loginRes = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password, false));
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
