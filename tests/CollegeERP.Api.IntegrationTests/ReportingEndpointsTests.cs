using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Reporting.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Reporting;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class ReportingEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public ReportingEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CentralizedReporting_SupportsRoleDashboardsDrillDownPdfExcelClosedXmlBackgroundQueueSchedulesDownloadLogsAndIsolation()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("rpt16.super@collegeerp.edu", "PhaseSixteen", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "RPT16A", "rpt16-alpha", "Analytics Alpha Tech", "AAT",
                "Alpha Owner", "owner.rpt16a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.rpt16a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "RPT16B", "rpt16-beta", "Analytics Beta College", "ABC",
                "Beta Owner", "owner.rpt16b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.rpt16b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        using var alphaClient = await ActivateAndLoginTenantUserAsync("owner.rpt16a@alpha.edu", "AlphaOwner!2026");
        using var betaClient = await ActivateAndLoginTenantUserAsync("owner.rpt16b@beta.edu", "BetaOwner!2026");

        // Seed academic structure + student so Enrollment/Attendance/Subscription reports return concrete data
        var campusA = collegeA.Campuses.First();
        var dept = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Knuth", null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "CS16", "B.Tech AI", null, CourseDeliveryMode.FullTime, 120),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var year = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, year.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        (await alphaClient.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "STU16-001", "Zara", null, "Kim",
                "zara.kim16@alpha.edu", "+15556001", new DateOnly(2006, 3, 15),
                StudentGender.Female, "O+", "Domestic", "General", "22 Tech Blvd", null,
                "Boston", "MA", "USA", "02115", campusA.Id, dept.Id, prog.Id, course.Id,
                null, year.Id, sem.Id, null, 1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // 1. Role Dashboard exposes all 13 categories for College Owner/Admin
        var dashboard = await alphaClient.GetFromJsonAsync<RoleDashboardDto>("/api/v1/reporting/dashboard", JsonOptions);
        dashboard.ShouldNotBeNull();
        dashboard.CollegeName.ShouldBe(collegeA.Name);
        dashboard.AllowedCategories.Count.ShouldBe(13);

        // 2. Query Enrollment with drill-down filter
        var enrollmentReport = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/reporting/query",
            new ReportFilterRequest(null, ReportCategory.Enrollment, null, null, null, null, null, null, null, "Course", "B.Tech AI"),
            JsonOptions)).Content.ReadFromJsonAsync<ReportDataResultDto>(JsonOptions);
        enrollmentReport!.TotalRows.ShouldBe(1);
        enrollmentReport.Rows[0][1].ShouldBe("Zara Kim");

        // 3. Query SubscriptionAnalytics
        var subReport = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/reporting/query",
            new ReportFilterRequest(null, ReportCategory.SubscriptionAnalytics, null, null, null, null, null, null, null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<ReportDataResultDto>(JsonOptions);
        subReport!.TotalRows.ShouldBeGreaterThanOrEqualTo(1);

        // 4. Synchronous PDF export (verifies valid %PDF- binary) + Download tracking audit
        var pdfRun = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/reporting/runs",
            new GenerateReportRunRequest(null, "Enrollment PDF", ReportCategory.Enrollment, ReportExportFormat.Pdf, false, null, null, null, null, null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<ReportExecutionRecordDto>(JsonOptions);
        pdfRun!.Status.ShouldBe(ReportRunStatus.Completed);
        pdfRun.FileSizeBytes.ShouldBeGreaterThan(200);

        var pdfBytes = await alphaClient.GetByteArrayAsync($"/api/v1/reporting/runs/{pdfRun.Id}/download");
        Encoding.ASCII.GetString(pdfBytes.Take(5).ToArray()).ShouldBe("%PDF-");

        // 5. Synchronous Excel ClosedXML export (verifies valid OpenXML 'PK' header)
        var xlsxRun = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/reporting/runs",
            new GenerateReportRunRequest(null, "Attendance Workbook", ReportCategory.Attendance, ReportExportFormat.Excel, false, null, null, null, null, null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<ReportExecutionRecordDto>(JsonOptions);
        xlsxRun!.Status.ShouldBe(ReportRunStatus.Completed);

        var xlsxBytes = await alphaClient.GetByteArrayAsync($"/api/v1/reporting/runs/{xlsxRun.Id}/download");
        xlsxBytes[0].ShouldBe((byte)'P');
        xlsxBytes[1].ShouldBe((byte)'K');

        // Verify download logs recorded both PDF and Excel downloads
        var downloadLogs = await alphaClient.GetFromJsonAsync<List<ReportDownloadLogDto>>("/api/v1/reporting/downloads", JsonOptions);
        downloadLogs!.Count.ShouldBeGreaterThanOrEqualTo(2);

        // 6. Background report generation + Scheduled Report creation & queue execution
        var bgRun = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/reporting/runs",
            new GenerateReportRunRequest(null, "Background Fee Collection", ReportCategory.FeeCollection, ReportExportFormat.Excel, true, null, null, null, null, null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<ReportExecutionRecordDto>(JsonOptions);
        bgRun!.Status.ShouldBe(ReportRunStatus.Queued);

        var schedule = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/reporting/schedules",
            new UpsertScheduledReportRequest(
                null, "DAILY_ENROLL_16", "Daily Enrollment PDF", ReportCategory.Enrollment,
                ReportExportFormat.Pdf, ReportScheduleFrequency.Daily, "Daily 6AM",
                "dean@alpha.edu", true, DateTimeOffset.UtcNow.AddMinutes(-5), null, null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<ScheduledReportDto>(JsonOptions);
        schedule!.IsActive.ShouldBeTrue();

        var queueSummary = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/reporting/process-queue", new { }, JsonOptions))
            .Content.ReadFromJsonAsync<ReportQueueProcessSummaryDto>(JsonOptions);
        queueSummary!.QueuedRunsProcessed.ShouldBeGreaterThanOrEqualTo(1);
        queueSummary.DueSchedulesExecuted.ShouldBeGreaterThanOrEqualTo(1);

        // 7. Strict Tenant Isolation: Beta College cannot see or download Alpha report runs
        var betaRuns = await betaClient.GetFromJsonAsync<List<ReportExecutionRecordDto>>("/api/v1/reporting/runs", JsonOptions);
        betaRuns!.ShouldNotContain(r => r.Id == pdfRun.Id);

        var crossDownload = await betaClient.GetAsync($"/api/v1/reporting/runs/{pdfRun.Id}/download");
        crossDownload.StatusCode.ShouldBe(HttpStatusCode.NotFound);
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
