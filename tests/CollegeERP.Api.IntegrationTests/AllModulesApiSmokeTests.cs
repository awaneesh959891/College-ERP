using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Admissions;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class AllModulesApiSmokeTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string DemoPassword = "DemoPass!2026";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly CustomWebApplicationFactory _factory;

    public AllModulesApiSmokeTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AllModules_MajorGetEndpoints_Return200AcrossRoles_AndEnforceTenantHeaderIsolation()
    {
        using var app = _factory.WithWebHostBuilder(b => b.UseSetting("DemoData:DefaultPassword", DemoPassword));

        Guid northstarId;
        Guid crestviewId;

        using (var scope = app.Services.CreateScope())
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DemoDataDatabaseSeeder>();
            await seeder.SeedAsync();

            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            northstarId = await db.Colleges.IgnoreQueryFilters()
                .Where(c => c.Slug == "northstar-tech" && !c.IsDeleted)
                .Select(c => c.Id)
                .SingleAsync();
            crestviewId = await db.Colleges.IgnoreQueryFilters()
                .Where(c => c.Slug == "crestview-arts" && !c.IsDeleted)
                .Select(c => c.Id)
                .SingleAsync();
        }

        // 1. Anonymous / Public Portals
        using (var anonClient = CreateClient(app))
        {
            await AssertAllGetOkAsync(anonClient, "Anonymous", [
                "/api/v1/system/status",
                "/api/v1/system/health",
                "/api/v1/public/website/colleges",
                "/api/v1/public/website/northstar-tech",
                "/api/v1/public/website/northstar-tech/logo",
                "/api/v1/public/website/northstar-tech/sitemap.xml",
                "/api/v1/public/admissions/colleges",
                "/api/v1/public/admissions/colleges/northstar-tech",
                "/api/v1/student-services/certificates/verify/NSIT-BON-2026-001",
                "/api/v1/subscriptions/plans/public"
            ]);
        }

        // 2. Platform Super Admin (with default fallback AND with X-Target-College-Id header)
        using (var superClient = CreateClient(app))
        {
            await LoginAsync(superClient, "superadmin@collegeerp.local", DemoPassword);

            string[] superAdminEndpoints =
            [
                // Phase 2 IAM
                "/api/v1/auth/me",
                "/api/v1/users",
                "/api/v1/roles",
                "/api/v1/roles/permissions",
                "/api/v1/security/audit-logs",
                "/api/v1/security/login-history",
                "/api/v1/profile",
                // Phase 3 SaaS
                "/api/v1/saas/dashboard",
                "/api/v1/colleges",
                "/api/v1/colleges/current",
                "/api/v1/subscriptions/plans",
                "/api/v1/subscriptions/features",
                // Phase 4 College Admin
                "/api/v1/admin/overview",
                "/api/v1/admin/structure/departments",
                "/api/v1/admin/structure/programs",
                "/api/v1/admin/structure/courses",
                "/api/v1/admin/structure/branches",
                "/api/v1/admin/structure/subjects",
                "/api/v1/admin/structure/sections",
                "/api/v1/admin/buildings",
                "/api/v1/admin/classrooms",
                "/api/v1/admin/academic-years",
                "/api/v1/admin/semesters",
                "/api/v1/admin/holidays",
                "/api/v1/admin/working-days",
                "/api/v1/admin/calendar-events",
                "/api/v1/admin/notices",
                "/api/v1/admin/document-templates",
                "/api/v1/admin/approval-workflows",
                // Phase 5 Admissions
                "/api/v1/admissions/cycles",
                "/api/v1/admissions/form-configs",
                "/api/v1/admissions/applications",
                "/api/v1/admissions/entrance-exams",
                "/api/v1/admissions/counseling-sessions",
                "/api/v1/admissions/quota-rules",
                "/api/v1/admissions/reports",
                // Phase 6 Students
                "/api/v1/students",
                "/api/v1/students/analytics",
                "/api/v1/students/disciplinary",
                "/api/v1/students/requests",
                "/api/v1/students/certificates",
                // Phase 7 Faculty
                "/api/v1/faculty",
                "/api/v1/faculty/subject-allocations",
                "/api/v1/faculty/class-allocations",
                "/api/v1/faculty/workload",
                "/api/v1/faculty/leaves",
                "/api/v1/faculty/substitutions",
                "/api/v1/faculty/announcements",
                "/api/v1/faculty/reports",
                // Phase 8 Timetable & Attendance
                "/api/v1/timetables",
                "/api/v1/timetables/faculty-availability",
                "/api/v1/timetables/room-availability?dayOfWeek=Monday&startTime=09:00:00&endTime=10:00:00",
                "/api/v1/attendance/rules",
                "/api/v1/attendance/sessions",
                "/api/v1/attendance/biometric/devices",
                "/api/v1/attendance/corrections",
                "/api/v1/attendance/analytics",
                // Phase 9 Exams
                "/api/v1/exams/grading-systems",
                "/api/v1/exams/types",
                "/api/v1/exams/cycles",
                "/api/v1/exams/question-bank",
                "/api/v1/exams/question-papers",
                "/api/v1/exam-results/revaluations",
                "/api/v1/exam-results/backlogs",
                "/api/v1/exam-results/analytics",
                // Phase 10 Finance
                "/api/v1/finance/dashboard",
                "/api/v1/finance/taxes",
                "/api/v1/finance/fee-structures",
                "/api/v1/finance/installment-plans",
                "/api/v1/finance/concession-schemes",
                "/api/v1/finance/assignments",
                "/api/v1/finance/invoices",
                "/api/v1/finance/payments",
                "/api/v1/finance/refunds",
                "/api/v1/finance/dues",
                "/api/v1/finance/reminders",
                "/api/v1/finance/ledger/accounts",
                "/api/v1/finance/ledger/trial-balance",
                "/api/v1/finance/ledger/entries",
                // Phase 11 LMS
                "/api/v1/lms/courses",
                "/api/v1/lms/question-bank",
                "/api/v1/lms/certificates",
                "/api/v1/lms/analytics",
                // Phase 12 Campus Operations
                "/api/v1/campus/library/books",
                "/api/v1/campus/library/issues",
                "/api/v1/campus/library/reservations",
                "/api/v1/campus/library/reports",
                "/api/v1/campus/hostel/buildings",
                "/api/v1/campus/hostel/rooms",
                "/api/v1/campus/hostel/allocations",
                "/api/v1/campus/hostel/reports",
                "/api/v1/campus/transport/drivers",
                "/api/v1/campus/transport/vehicles",
                "/api/v1/campus/transport/routes",
                "/api/v1/campus/transport/assignments",
                "/api/v1/campus/transport/reports",
                // Phase 13 HR & Placement
                "/api/v1/hr/departments",
                "/api/v1/hr/designations",
                "/api/v1/hr/employees",
                "/api/v1/hr/leave-policies",
                "/api/v1/hr/leave-requests",
                "/api/v1/hr/attendance",
                "/api/v1/hr/payroll/configuration",
                "/api/v1/hr/payroll/statutory-rules",
                "/api/v1/hr/payroll/salary-structures",
                "/api/v1/hr/payroll/runs",
                "/api/v1/hr/payroll/payslips",
                "/api/v1/hr/payroll/reimbursements",
                "/api/v1/hr/reports",
                "/api/v1/placement/companies",
                "/api/v1/placement/drives",
                "/api/v1/placement/applications",
                "/api/v1/placement/interviews",
                "/api/v1/placement/offers",
                "/api/v1/placement/statistics",
                // Phase 14 Notifications
                "/api/v1/notifications/inbox",
                "/api/v1/notifications/unread-count",
                "/api/v1/notifications/templates",
                "/api/v1/notifications/channels",
                "/api/v1/notifications/preferences",
                "/api/v1/notifications/history",
                "/api/v1/notifications/analytics",
                // Phase 15 Parent & Student Services
                "/api/v1/parent-portal/linked-students",
                "/api/v1/student-services/summary",
                "/api/v1/student-services/approval-chains",
                "/api/v1/student-services/requests",
                "/api/v1/student-services/certificates",
                "/api/v1/student-services/grievances",
                "/api/v1/student-services/tickets",
                // Phase 16 Reporting
                "/api/v1/reporting/dashboard",
                "/api/v1/reporting/runs",
                "/api/v1/reporting/downloads",
                "/api/v1/reporting/schedules",
                // Phase 17 Website CMS
                "/api/v1/website/cms/overview",
                "/api/v1/website/cms/config",
                "/api/v1/website/cms/navigation",
                "/api/v1/website/cms/pages",
                "/api/v1/website/cms/content",
                "/api/v1/website/cms/media",
                "/api/v1/website/cms/downloads",
                "/api/v1/website/cms/contacts",
                "/api/v1/website/cms/seo/sitemap-preview",
                // Phase 18 Advanced SaaS
                "/api/v1/saas/platform/maintenance",
                "/api/v1/saas/platform/announcements",
                "/api/v1/saas/platform/feature-flags",
                "/api/v1/saas/platform/audit-dashboard",
                "/api/v1/saas/platform/tickets",
                "/api/v1/saas/commercial/invoices",
                "/api/v1/saas/commercial/metering",
                "/api/v1/saas/commercial/domains",
                "/api/v1/saas/commercial/white-label",
                "/api/v1/saas/commercial/integrations",
                "/api/v1/saas/commercial/webhooks",
                "/api/v1/saas/commercial/api-keys"
            ];

            // Default smart fallback (no header)
            await AssertAllGetOkAsync(superClient, "SuperAdmin (Default)", superAdminEndpoints);

            // Explicit active college header (Northstar)
            superClient.DefaultRequestHeaders.Add("X-Target-College-Id", northstarId.ToString());
            await AssertAllGetOkAsync(superClient, "SuperAdmin (X-Target-College-Id=Northstar)", [
                "/api/v1/admin/overview",
                "/api/v1/students",
                "/api/v1/faculty",
                "/api/v1/timetables",
                "/api/v1/exams/cycles",
                "/api/v1/finance/dashboard",
                "/api/v1/lms/courses",
                "/api/v1/campus/library/books",
                "/api/v1/hr/employees",
                "/api/v1/reporting/dashboard",
                "/api/v1/website/cms/overview"
            ]);
        }

        // 3. College Owner + Strict Tenant Header Spoofing Rejection (403)
        using (var ownerClient = CreateClient(app))
        {
            await LoginAsync(ownerClient, "admin@northstar.edu", DemoPassword);
            await AssertAllGetOkAsync(ownerClient, "CollegeOwner", [
                "/api/v1/admin/overview",
                "/api/v1/students",
                "/api/v1/faculty",
                "/api/v1/finance/dashboard",
                "/api/v1/website/cms/overview",
                "/api/v1/saas/commercial/invoices"
            ]);

            ownerClient.DefaultRequestHeaders.Add("X-Target-College-Id", crestviewId.ToString());
            var spoofResp = await ownerClient.GetAsync("/api/v1/admin/overview");
            spoofResp.StatusCode.ShouldBe(
                HttpStatusCode.Forbidden,
                "Tenant user must be rejected with 403 when attempting to spoof X-Target-College-Id.");
        }

        // 4. Faculty Portal
        using (var facultyClient = CreateClient(app))
        {
            await LoginAsync(facultyClient, "elena.rostova@northstar.edu", DemoPassword);
            await AssertAllGetOkAsync(facultyClient, "Faculty", [
                "/api/v1/faculty-portal/dashboard",
                "/api/v1/faculty-portal/attendance-sessions",
                "/api/v1/faculty-portal/assignments",
                "/api/v1/timetables/faculty-view",
                "/api/v1/lms/courses",
                "/api/v1/notifications/inbox"
            ]);
        }

        // 5. Student Portal
        using (var studentClient = CreateClient(app))
        {
            await LoginAsync(studentClient, "aarav.sharma@northstar.edu", DemoPassword);
            await AssertAllGetOkAsync(studentClient, "Student", [
                "/api/v1/student-portal/dashboard",
                "/api/v1/timetables/student-view",
                "/api/v1/attendance/my-attendance",
                "/api/v1/exams/my-hall-tickets",
                "/api/v1/exam-results/transcript",
                "/api/v1/lms/courses",
                "/api/v1/finance/invoices",
                "/api/v1/student-services/requests",
                "/api/v1/notifications/inbox"
            ]);
        }

        // 6. Parent Portal
        using (var parentClient = CreateClient(app))
        {
            await LoginAsync(parentClient, "rajesh.sharma@northstar.edu", DemoPassword);
            await AssertAllGetOkAsync(parentClient, "Parent", [
                "/api/v1/parent-portal/linked-students",
                "/api/v1/parent-portal/dashboard",
                "/api/v1/parent-portal/messages",
                "/api/v1/parent-portal/meetings",
                "/api/v1/notifications/inbox"
            ]);
        }
    }

    [Fact]
    public async Task PublicAdmissionPortal_AnonymousSubmitAndTrack_SucceedsEndToEnd()
    {
        using var app = _factory.WithWebHostBuilder(b => b.UseSetting("DemoData:DefaultPassword", DemoPassword));

        using (var scope = app.Services.CreateScope())
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DemoDataDatabaseSeeder>();
            await seeder.SeedAsync();
        }

        using var anonClient = CreateClient(app);
        await RefreshCsrfHeaderAsync(anonClient);

        var portalResp = await anonClient.GetAsync("/api/v1/public/admissions/colleges/northstar-tech");
        portalResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var portal = await portalResp.Content.ReadFromJsonAsync<PublicCollegePortalDto>(JsonOptions);
        portal.ShouldNotBeNull();
        portal.OpenCycles.Count.ShouldBeGreaterThan(0);
        portal.Courses.Count.ShouldBeGreaterThan(0);

        var submitRequest = new SubmitPublicApplicationRequest(
            AdmissionCycleId: portal.OpenCycles[0].Id,
            FirstName: "Rohan",
            LastName: "Mehta",
            Email: "rohan.mehta.smoke@example.com",
            PhoneNumber: "+1-555-0194",
            DateOfBirth: new DateOnly(2006, 5, 15),
            Gender: "Male",
            Address: "742 Evergreen Terrace",
            City: "San Jose",
            State: "California",
            Country: "USA",
            GuardianName: null,
            GuardianPhone: null,
            Category: ReservationCategory.General,
            PreviousQualification: "High School Senior Secondary",
            PreviousInstitution: "Mission High School",
            PreviousBoard: null,
            PreviousPercentage: 91.5m,
            PassingYear: 2026,
            PreferredCourseId: portal.Courses[0].CourseId,
            PreferredBranchId: portal.Courses[0].Branches.FirstOrDefault()?.BranchId,
            SecondCourseId: null,
            SecondBranchId: null,
            CustomFormValues: new Dictionary<string, string>(),
            SubmitImmediately: true);

        var submitResp = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/colleges/northstar-tech/applications",
            submitRequest,
            JsonOptions);
        var submitRaw = await submitResp.Content.ReadAsStringAsync();
        submitResp.StatusCode.ShouldBe(HttpStatusCode.Created, submitRaw);

        var receipt = await submitResp.Content.ReadFromJsonAsync<SubmitPublicApplicationResponse>(JsonOptions);
        receipt.ShouldNotBeNull();
        receipt.ApplicationNumber.ShouldNotBeNullOrWhiteSpace();
        receipt.TrackingAccessCode.ShouldNotBeNullOrWhiteSpace();

        var trackResp = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/track",
            new TrackPublicApplicationRequest(receipt.ApplicationNumber, receipt.TrackingAccessCode),
            JsonOptions);
        var trackRaw = await trackResp.Content.ReadAsStringAsync();
        trackResp.StatusCode.ShouldBe(HttpStatusCode.OK, trackRaw);

        var tracked = await trackResp.Content.ReadFromJsonAsync<AdmissionApplicationDetailDto>(JsonOptions);
        tracked.ShouldNotBeNull();
        tracked.ApplicationNumber.ShouldBe(receipt.ApplicationNumber);
        tracked.FirstName.ShouldBe("Rohan");
        tracked.LastName.ShouldBe("Mehta");

        // 1. Public applicant document upload + download (application/pdf)
        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<<>>\nendobj\ntrailer\n<<>>\n%%EOF");
        using (var pubForm = new MultipartFormDataContent())
        {
            pubForm.Add(new StringContent(receipt.TrackingAccessCode), "trackingAccessCode");
            pubForm.Add(new StringContent("TRANSCRIPT"), "documentTypeCode");
            pubForm.Add(new StringContent("High School Transcript"), "documentName");
            var fileContent = new ByteArrayContent(pdfBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            pubForm.Add(fileContent, "file", "transcript.pdf");

            var pubUploadResp = await anonClient.PostAsync(
                $"/api/v1/public/admissions/applications/{receipt.ApplicationId}/documents",
                pubForm);
            var pubUploadRaw = await pubUploadResp.Content.ReadAsStringAsync();
            pubUploadResp.StatusCode.ShouldBe(HttpStatusCode.Created, pubUploadRaw);
            var pubDoc = await pubUploadResp.Content.ReadFromJsonAsync<AdmissionDocumentDto>(JsonOptions);
            pubDoc.ShouldNotBeNull();

            var pubDownloadResp = await anonClient.GetAsync(
                $"/api/v1/public/admissions/applications/{receipt.ApplicationId}/documents/{pubDoc.Id}/download?trackingAccessCode={Uri.EscapeDataString(receipt.TrackingAccessCode)}");
            pubDownloadResp.StatusCode.ShouldBe(HttpStatusCode.OK);
            pubDownloadResp.Content.Headers.ContentType?.MediaType.ShouldBe("application/pdf");
        }

        // 2. Authenticated reviewer document upload + download inside Review Drawer workflow
        using var adminClient = CreateClient(app);
        await LoginAsync(adminClient, "admin@northstar.edu", DemoPassword);
        using (var adminForm = new MultipartFormDataContent())
        {
            adminForm.Add(new StringContent("ID_PROOF"), "documentTypeCode");
            adminForm.Add(new StringContent("Reviewer Uploaded Passport"), "documentName");
            var fileContent = new ByteArrayContent(pdfBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            adminForm.Add(fileContent, "file", "passport.pdf");

            var adminUploadResp = await adminClient.PostAsync(
                $"/api/v1/admissions/applications/{receipt.ApplicationId}/documents",
                adminForm);
            var adminUploadRaw = await adminUploadResp.Content.ReadAsStringAsync();
            adminUploadResp.StatusCode.ShouldBe(HttpStatusCode.Created, adminUploadRaw);
            var adminDoc = await adminUploadResp.Content.ReadFromJsonAsync<AdmissionDocumentDto>(JsonOptions);
            adminDoc.ShouldNotBeNull();

            var adminDownloadResp = await adminClient.GetAsync(
                $"/api/v1/admissions/documents/{adminDoc.Id}/download");
            adminDownloadResp.StatusCode.ShouldBe(HttpStatusCode.OK);
            adminDownloadResp.Content.Headers.ContentType?.MediaType.ShouldBe("application/pdf");
        }
    }

    private static HttpClient CreateClient(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> app) =>
        app.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

    private static async Task AssertAllGetOkAsync(HttpClient client, string actorLabel, IEnumerable<string> endpoints)
    {
        var failures = new List<string>();
        foreach (var endpoint in endpoints)
        {
            var resp = await client.GetAsync(endpoint);
            if (resp.StatusCode != HttpStatusCode.OK)
            {
                var body = await resp.Content.ReadAsStringAsync();
                failures.Add($"[{actorLabel}] GET {endpoint} -> {(int)resp.StatusCode} {resp.StatusCode}: {body}");
            }
        }

        failures.ShouldBeEmpty(string.Join(Environment.NewLine, failures));
    }

    private static async Task LoginAsync(HttpClient client, string email, string password)
    {
        await RefreshCsrfHeaderAsync(client);
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password, false));
        var raw = await resp.Content.ReadAsStringAsync();
        resp.StatusCode.ShouldBe(HttpStatusCode.OK, $"Login failed for {email}: {raw}");
        await RefreshCsrfHeaderAsync(client);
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
