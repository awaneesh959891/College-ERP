using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Notifications;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class NotificationsEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public NotificationsEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task NotificationEngine_SupportsTemplatesWhatsAppAuthPreferencesRetriesDeadLetterReplayJobsInboxAndTenantIsolation()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("ntf14.super@collegeerp.edu", "PhaseFourteen", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "NTF14A", "ntf14-alpha", "Notify Alpha University", "NAU",
                "Alpha Owner", "owner.ntf14a@alpha.edu", null, "Seattle", "WA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.ntf14a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "NTF14B", "ntf14-beta", "Notify Beta College", "NBC",
                "Beta Owner", "owner.ntf14b@beta.edu", null, "Denver", "CO", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.ntf14b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        using var alphaClient = await ActivateAndLoginTenantUserAsync("owner.ntf14a@alpha.edu", "AlphaOwner!2026");
        using var betaClient = await ActivateAndLoginTenantUserAsync("owner.ntf14b@beta.edu", "BetaOwner!2026");

        var alphaProfile = await alphaClient.GetFromJsonAsync<CurrentUserDto>("/api/v1/auth/me", JsonOptions);
        alphaProfile.ShouldNotBeNull();

        // 1. Tenant template creation & rendering + Idempotent deduplication
        var tmplRes = await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/templates",
            new CreateNotificationTemplateRequest(
                null,
                "FEE_REMINDER_EMAIL",
                "Fee Reminder Notice",
                NotificationEventType.FeeReminder,
                NotificationChannel.Email,
                "Tuition Balance for {{studentName}}",
                "Hi {{studentName}}, please clear {{amount}} before {{dueDate}}.",
                "en-US"),
            JsonOptions);
        tmplRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var dispatch1 = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-IDEM-001", NotificationEventType.FeeReminder, NotificationChannel.Email,
                NotificationPriority.High, alphaProfile.Id, "owner.ntf14a@alpha.edu", "Alpha Owner",
                "FEE_REMINDER_EMAIL", null, null, "/finance/operations", null,
                new Dictionary<string, string> { ["studentName"] = "Maya", ["amount"] = "$950", ["dueDate"] = "2026-12-30" },
                DispatchImmediately: true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        dispatch1!.Status.ShouldBe(NotificationDeliveryStatus.Delivered);
        dispatch1.Subject.ShouldBe("Tuition Balance for Maya");
        dispatch1.Body.ShouldBe("Hi Maya, please clear $950 before 2026-12-30.");

        // Same IdempotencyKey must return the exact same message without duplicating
        var dispatch1Repeat = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-IDEM-001", NotificationEventType.FeeReminder, NotificationChannel.Email,
                NotificationPriority.High, alphaProfile.Id, "owner.ntf14a@alpha.edu", "Alpha Owner",
                "FEE_REMINDER_EMAIL", null, null, "/finance/operations", null, null, true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        dispatch1Repeat!.Id.ShouldBe(dispatch1.Id);

        // 2. WhatsApp requires explicit tenant authorization before delivery succeeds
        await alphaClient.PutAsJsonAsync(
            "/api/v1/notifications/channels",
            new UpsertChannelConfigRequest(null, NotificationChannel.WhatsApp, IsEnabled: true, IsAuthorized: false,
                "MetaWhatsApp", "+15559990001", MaxRetries: 1, BaseRetryDelaySeconds: 1, DailyRateLimit: 1000),
            JsonOptions);

        var unauthWa = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-WA-BLOCK", NotificationEventType.AdmissionUpdate, NotificationChannel.WhatsApp,
                NotificationPriority.Normal, null, "+15551112233", "Applicant",
                null, "Offer Ready", "Your admission offer is ready.", "/admissions", null, null, true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        unauthWa!.Status.ShouldBe(NotificationDeliveryStatus.DeadLettered);
        unauthWa.LastError!.ShouldContain("authorized");

        // Enable authorization and verify WhatsApp succeeds
        await alphaClient.PutAsJsonAsync(
            "/api/v1/notifications/channels",
            new UpsertChannelConfigRequest(null, NotificationChannel.WhatsApp, IsEnabled: true, IsAuthorized: true,
                "MetaWhatsApp", "+15559990001", MaxRetries: 2, BaseRetryDelaySeconds: 1, DailyRateLimit: 1000),
            JsonOptions);

        var authWa = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-WA-OK", NotificationEventType.AdmissionUpdate, NotificationChannel.WhatsApp,
                NotificationPriority.Normal, null, "+15551112233", "Applicant",
                null, "Offer Ready", "Your admission offer is ready.", "/admissions", null, null, true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        authWa!.Status.ShouldBe(NotificationDeliveryStatus.Delivered);

        // 3. Preference opt-out suppresses delivery cleanly
        var prefRes = await alphaClient.PutAsJsonAsync(
            "/api/v1/notifications/preferences",
            new UpsertUserNotificationPreferenceRequest(null, NotificationEventType.LibraryReminder,
                EnableInApp: true, EnableEmail: false, EnableSms: false, EnablePush: true, EnableWhatsApp: false),
            JsonOptions);
        prefRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var suppressedMsg = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-PREF-OPT-OUT", NotificationEventType.LibraryReminder, NotificationChannel.Email,
                NotificationPriority.Low, alphaProfile.Id, "owner.ntf14a@alpha.edu", "Alpha Owner",
                null, "Book Due", "Return book", null, null, null, true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        suppressedMsg!.Status.ShouldBe(NotificationDeliveryStatus.SuppressedByPreference);

        // 4. Retry backoff + Dead-Letter creation + DLQ Replay recovery
        await alphaClient.PutAsJsonAsync(
            "/api/v1/notifications/channels",
            new UpsertChannelConfigRequest(null, NotificationChannel.Email, IsEnabled: true, IsAuthorized: true,
                "SmtpRelay", "noreply@alpha.edu", MaxRetries: 1, BaseRetryDelaySeconds: 1, DailyRateLimit: 5000),
            JsonOptions);

        var bounced = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-DLQ-1", NotificationEventType.ExamAnnouncement, NotificationChannel.Email,
                NotificationPriority.Urgent, null, "fail://bad@alpha.edu", "Bad Address",
                null, "Exam Update", "Hall changed", null, null, null, true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        bounced!.Status.ShouldBe(NotificationDeliveryStatus.DeadLettered);

        var dlqs = await alphaClient.GetFromJsonAsync<List<NotificationDeadLetterDto>>("/api/v1/notifications/dead-letters", JsonOptions);
        var dlqEntry = dlqs!.First(d => d.NotificationMessageId == bounced.Id);

        var replayed = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/notifications/dead-letters/{dlqEntry.Id}/replay",
            new ReplayDeadLetterRequest(null, "recovered@alpha.edu", true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        replayed!.Status.ShouldBe(NotificationDeliveryStatus.Delivered);
        replayed.RecipientAddress.ShouldBe("recovered@alpha.edu");

        // 5. Automation Job creation & immediate execution -> In-App Inbox + Unread Count + Mark Read + Mark All Read
        var jobRes = await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/automation-jobs",
            new CreateAutomationJobRequest(
                null, "ALPHA-ATTN-ALERT", "Attendance Shortage Broadcast", NotificationEventType.AttendanceAlert,
                "InApp", "Daily 9AM", 1440, null, null, "Attendance Alert", "Your attendance fell below 75%.", true),
            JsonOptions);
        jobRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var job = (await jobRes.Content.ReadFromJsonAsync<ScheduledAutomationJobDto>(JsonOptions))!;

        var runRes = await alphaClient.PostAsJsonAsync($"/api/v1/notifications/automation-jobs/{job.Id}/run", new { }, JsonOptions);
        runRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var ranJob = (await runRes.Content.ReadFromJsonAsync<ScheduledAutomationJobDto>(JsonOptions))!;
        ranJob.ExecutionCount.ShouldBe(1);

        // Also dispatch 2 direct In-App notifications to Alpha Owner and verify unread badge & mark read flow
        var inApp1 = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-INAPP-1", NotificationEventType.ResultPublished, NotificationChannel.InApp,
                NotificationPriority.High, alphaProfile.Id, "owner.ntf14a@alpha.edu", "Alpha Owner",
                null, "Results Out", "Semester 5 grades published.", "/exams/grade-cards", null, null, true),
            JsonOptions)).Content.ReadFromJsonAsync<NotificationMessageDto>(JsonOptions);
        inApp1!.Status.ShouldBe(NotificationDeliveryStatus.Delivered);

        await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch",
            new DispatchNotificationRequest(
                null, "ALPHA-INAPP-2", NotificationEventType.LeaveApproval, NotificationChannel.InApp,
                NotificationPriority.Normal, alphaProfile.Id, "owner.ntf14a@alpha.edu", "Alpha Owner",
                null, "Leave Approved", "Your leave request is approved.", "/hr/employees", null, null, true),
            JsonOptions);

        var unreadBefore = await alphaClient.GetFromJsonAsync<int>("/api/v1/notifications/unread-count", JsonOptions);
        unreadBefore.ShouldBeGreaterThanOrEqualTo(2);

        var markOne = await alphaClient.PostAsJsonAsync($"/api/v1/notifications/inbox/{inApp1.Id}/read", new { }, JsonOptions);
        markOne.StatusCode.ShouldBe(HttpStatusCode.OK);

        var markAll = await alphaClient.PostAsJsonAsync("/api/v1/notifications/inbox/read-all", new { }, JsonOptions);
        markAll.StatusCode.ShouldBe(HttpStatusCode.OK);
        var unreadAfter = await alphaClient.GetFromJsonAsync<int>("/api/v1/notifications/unread-count", JsonOptions);
        unreadAfter.ShouldBe(0);

        // Bulk dispatch + process queue
        var bulkRes = await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/dispatch/bulk",
            new BulkNotificationRequest(
                null, "ALPHA-BULK-1", NotificationEventType.AssignmentDeadline,
                [NotificationChannel.InApp, NotificationChannel.Push], NotificationPriority.Normal,
                null, "Assignment Due", "Submit lab report tonight.", "/lms/catalog", null,
                [new BulkRecipientInput(alphaProfile.Id, "owner.ntf14a@alpha.edu", "Alpha Owner")],
                null, DispatchImmediately: false),
            JsonOptions);
        bulkRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var queueSummary = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/notifications/process-queue", new { }, JsonOptions))
            .Content.ReadFromJsonAsync<QueueProcessSummaryDto>(JsonOptions);
        queueSummary!.DeliveredCount.ShouldBeGreaterThanOrEqualTo(2);

        // 6. Strict Tenant Isolation: Beta College must NOT see Alpha templates, DLQs, or replay Alpha DLQ
        var betaTemplates = await betaClient.GetFromJsonAsync<List<NotificationTemplateDto>>("/api/v1/notifications/templates", JsonOptions);
        betaTemplates!.ShouldNotContain(t => t.Code == "FEE_REMINDER_EMAIL");

        var crossReplay = await betaClient.PostAsJsonAsync(
            $"/api/v1/notifications/dead-letters/{dlqEntry.Id}/replay",
            new ReplayDeadLetterRequest(null, "hack@beta.edu", true),
            JsonOptions);
        crossReplay.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Analytics check
        var analytics = await alphaClient.GetFromJsonAsync<NotificationAnalyticsDto>("/api/v1/notifications/analytics", JsonOptions);
        analytics!.CollegeName.ShouldBe(collegeA.Name);
        analytics.DeliveredCount.ShouldBeGreaterThanOrEqualTo(5);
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
