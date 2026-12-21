using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Services.Dtos;
using CollegeERP.Application.Website.Dtos;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class DemoDataSeederTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public DemoDataSeederTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DemoDataDatabaseSeeder_IsIdempotent_AndPopulatesAllModulesImagesPdfsAndEndToEndEndpoints()
    {
        const string demoPassword = "DemoPass!2026";
        using var app = _factory.WithWebHostBuilder(b => b.UseSetting("DemoData:DefaultPassword", demoPassword));

        using (var scope = app.Services.CreateScope())
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DemoDataDatabaseSeeder>();
            await seeder.SeedAsync();
            // Run a second time to verify idempotency (no duplicates, no exceptions)
            await seeder.SeedAsync();

            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            (await db.Colleges.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.Departments.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(5);
            (await db.Courses.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(5);
            (await db.AdmissionApplications.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.Students.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.FacultyMembers.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.TimetableEntries.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.StudentSemesterResults.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.FeeInvoices.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.LmsCourses.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(2);
            (await db.LibraryBooks.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.HostelBuildings.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(2);
            (await db.TransportRoutes.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(2);
            (await db.HrEmployees.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.PlacementCompanies.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.NotificationMessages.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.VerifiableStudentCertificates.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(2);
            (await db.ReportExecutions.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(2);
            (await db.WebsiteMediaItems.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(6);
            (await db.WebsiteDownloadItems.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
            (await db.SubscriptionInvoices.IgnoreQueryFilters().CountAsync()).ShouldBeGreaterThanOrEqualTo(3);
        }

        using var client = app.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        // 1. Public Website Directory
        var directory = await client.GetFromJsonAsync<List<PublicWebsiteDirectoryItemDto>>("/api/v1/public/website/colleges", JsonOptions);
        directory.ShouldNotBeNull();
        directory.Count.ShouldBeGreaterThanOrEqualTo(2);
        directory.ShouldContain(c => c.Slug == "northstar-tech" && c.HasLogo);
        directory.ShouldContain(c => c.Slug == "crestview-arts" && c.HasLogo);

        // 2. Public College Website Detail
        var site = await client.GetFromJsonAsync<PublicCollegeWebsiteDto>("/api/v1/public/website/northstar-tech", JsonOptions);
        site.ShouldNotBeNull();
        site.College.HasLogo.ShouldBeTrue();
        site.PhotoGallery.Count.ShouldBe(3);
        site.VideoGallery.Count.ShouldBe(2);
        site.Downloads.Count.ShouldBe(3);
        site.Departments.Count.ShouldBe(3);
        site.Courses.Count.ShouldBe(3);
        site.Faculty.Count.ShouldBe(3);
        site.PlacementHighlights.ApprovedCompaniesCount.ShouldBe(3);

        // 3. Real PNG Logo Magic Bytes (89 50 4E 47)
        var logoResp = await client.GetAsync("/api/v1/public/website/northstar-tech/logo");
        logoResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        logoResp.Content.Headers.ContentType?.MediaType.ShouldBe("image/png");
        var logoBytes = await logoResp.Content.ReadAsByteArrayAsync();
        logoBytes.Length.ShouldBeGreaterThan(100);
        logoBytes[0].ShouldBe((byte)0x89);
        logoBytes[1].ShouldBe((byte)0x50);
        logoBytes[2].ShouldBe((byte)0x4E);
        logoBytes[3].ShouldBe((byte)0x47);

        // 4. Real PNG Gallery Photo Magic Bytes
        var firstPhoto = site.PhotoGallery[0];
        var photoResp = await client.GetAsync($"/api/v1/public/website/northstar-tech/media/{firstPhoto.Id}/file");
        photoResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        photoResp.Content.Headers.ContentType?.MediaType.ShouldBe("image/png");
        var photoBytes = await photoResp.Content.ReadAsByteArrayAsync();
        photoBytes[0].ShouldBe((byte)0x89);
        photoBytes[1].ShouldBe((byte)0x50);
        photoBytes[2].ShouldBe((byte)0x4E);
        photoBytes[3].ShouldBe((byte)0x47);

        // 5. Real PDF Download Center Magic Bytes (%PDF)
        var firstDownload = site.Downloads[0];
        var pdfResp = await client.GetAsync($"/api/v1/public/website/northstar-tech/downloads/{firstDownload.Id}/file");
        pdfResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        pdfResp.Content.Headers.ContentType?.MediaType.ShouldBe("application/pdf");
        var pdfBytes = await pdfResp.Content.ReadAsByteArrayAsync();
        Encoding.ASCII.GetString(pdfBytes, 0, 4).ShouldBe("%PDF");

        // 6. Public Admissions Portal Announcements & Detail (FormConfig & QuotaRules JSON parsing)
        var admColleges = await client.GetFromJsonAsync<List<PublicCollegeAnnouncementDto>>(
            "/api/v1/public/admissions/colleges", JsonOptions);
        admColleges.ShouldNotBeNull();
        admColleges.ShouldContain(c => c.Slug == "northstar-tech" && c.OpenCycleCount >= 2);

        var admPortalResp = await client.GetAsync("/api/v1/public/admissions/colleges/northstar-tech");
        var admPortalRaw = await admPortalResp.Content.ReadAsStringAsync();
        admPortalResp.StatusCode.ShouldBe(HttpStatusCode.OK, admPortalRaw);
        var admPortal = await admPortalResp.Content.ReadFromJsonAsync<PublicCollegePortalDto>(JsonOptions);
        admPortal.ShouldNotBeNull();
        admPortal.OpenCycles.Count.ShouldBeGreaterThanOrEqualTo(2);
        var fallCycle = admPortal.OpenCycles.First(c => c.Code == "FALL-2026-UG");
        fallCycle.FormConfig.ShouldNotBeNull();
        fallCycle.FormConfig.Fields.Count.ShouldBe(2);
        fallCycle.FormConfig.RequiredDocuments.Count.ShouldBe(3);
        fallCycle.QuotaRules.Count.ShouldBe(3);

        // 7. QR Certificate Verification
        var certVerify = await client.GetFromJsonAsync<PublicCertificateVerificationDto>(
            "/api/v1/student-services/certificates/verify/NSIT-BON-2026-001", JsonOptions);
        certVerify.ShouldNotBeNull();
        certVerify.IsValid.ShouldBeTrue();
        certVerify.StudentFullName.ShouldBe("Aarav Sharma");

        // 8. Demo Account Logins (Super Admin & College Owner) + Authenticated Governance Workflows
        await RefreshCsrfHeaderAsync(client);
        var loginSuper = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest("superadmin@collegeerp.local", demoPassword, false));
        loginSuper.StatusCode.ShouldBe(HttpStatusCode.OK);

        await RefreshCsrfHeaderAsync(client);
        var loginOwner = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest("admin@northstar.edu", demoPassword, false));
        loginOwner.StatusCode.ShouldBe(HttpStatusCode.OK);

        var workflows = await client.GetFromJsonAsync<PagedResponse<ApprovalWorkflowDto>>(
            "/api/v1/admin/approval-workflows", JsonOptions);
        workflows.ShouldNotBeNull();
        workflows.Items.Count.ShouldBeGreaterThanOrEqualTo(1);
        workflows.Items.First().Steps.Count.ShouldBe(2);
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
