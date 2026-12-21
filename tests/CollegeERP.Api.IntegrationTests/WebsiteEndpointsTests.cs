using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Application.Website.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Domain.Website;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class WebsiteEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public WebsiteEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CollegeWebsiteAndCms_SupportsBrandingWorkflowUploadsPublicSiteSitemapContactAndTenantIsolation()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("web17.super@collegeerp.edu", "PhaseSeventeen", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "WEB17A", "web17-alpha", "Northstar Engineering University", "NEU",
                "Alpha Owner", "owner.web17a@alpha.edu", null, "Seattle", "WA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.web17a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "WEB17B", "web17-beta", "Southbend Liberal Arts", "SLA",
                "Beta Owner", "owner.web17b@beta.edu", null, "Denver", "CO", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.web17b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        using var alphaClient = await ActivateAndLoginTenantUserAsync("owner.web17a@alpha.edu", "AlphaOwner!2026");
        using var betaClient = await ActivateAndLoginTenantUserAsync("owner.web17b@beta.edu", "BetaOwner!2026");
        using var anonClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(anonClient);

        // 1. Seed Department & Course so the public website projects real academic catalog data
        var campusA = collegeA.Campuses.First();
        var dept = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "AI", "Artificial Intelligence", "AI", "Dr. Ada Lovelace", "ai@northstar.edu", null, "AI & Robotics dept"),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech Honours", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "AI401", "B.Tech Machine Learning", "Deep learning systems", CourseDeliveryMode.FullTime, 90),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // 2. Initialize CMS Overview (auto-provisions unpublished default config & default nav links)
        var initialOverview = await alphaClient.GetFromJsonAsync<WebsiteCmsOverviewDto>("/api/v1/website/cms/overview", JsonOptions);
        initialOverview.ShouldNotBeNull();
        initialOverview.Config.IsPublished.ShouldBeFalse();

        // Unpublished site must return 404 publicly
        var unpublishedResp = await anonClient.GetAsync($"/api/v1/public/website/{collegeA.Slug}");
        unpublishedResp.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Update branding & SEO configuration, then publish site
        var updatedCfgRes = await alphaClient.PutAsJsonAsync(
            "/api/v1/website/cms/config",
            new UpdateWebsiteSiteConfigRequest(
                null,
                "Northstar Engineering University",
                "Innovating Tomorrow's Systems",
                "Admissions 2027 Open",
                "Build High-Impact Engineering Careers",
                "NAAC A+ accredited campus powered by live research labs and verified placements.",
                "Apply Online",
                $"/admissions/portal/{collegeA.Slug}",
                "Explore Courses",
                "#courses",
                null,
                "Northstar advances multidisciplinary education across AI, Robotics, and Clean Energy.",
                "Global leadership in ethical technology.",
                "Accessible research-driven higher education.",
                "Welcome to Northstar Campus.",
                "Dr. Alan Grant",
                "#1d4ed8",
                "#0ea5e9",
                "#10b981",
                "Inter",
                true,
                "Fall 2027 admissions open now.",
                "Northstar Engineering University Official Portal",
                null,
                "admissions@northstar.edu",
                "+1-206-555-0140",
                "[]",
                "{page} • Northstar University",
                "Official website for Northstar Engineering University departments, admissions, and placements.",
                "engineering, ai, robotics, admissions",
                null,
                null,
                true));
        updatedCfgRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var publishSiteRes = await alphaClient.PostAsJsonAsync(
            "/api/v1/website/cms/config/publish",
            new PublishSiteRequest(null, true));
        publishSiteRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 3. Create Page & exercise Draft -> InReview -> Publish workflow
        var createdPage = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/website/cms/pages",
            new UpsertWebsitePageRequest(
                null, "Research Centers", "Campus Research Centers",
                "AI, Quantum, and Green Energy institutes.",
                "# Research Labs\nOver 20 funded student laboratories.",
                null, "standard", 1, "Research • Northstar", "Research overview", "research, labs"),
            JsonOptions)).Content.ReadFromJsonAsync<WebsitePageDto>(JsonOptions);
        createdPage!.Status.ShouldBe(WebsitePublishStatus.Draft);

        // Draft page is not yet accessible on public website
        (await anonClient.GetAsync($"/api/v1/public/website/{collegeA.Slug}/pages/{createdPage.Slug}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var reviewRes = await alphaClient.PostAsJsonAsync(
            $"/api/v1/website/cms/pages/{createdPage.Id}/workflow",
            new ContentWorkflowTransitionRequest(null, "SubmitForReview", "Ready for dean approval"));
        reviewRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var publishPageRes = await alphaClient.PostAsJsonAsync(
            $"/api/v1/website/cms/pages/{createdPage.Id}/workflow",
            new ContentWorkflowTransitionRequest(null, "Publish", "Approved for launch"));
        publishPageRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 4. Create & Publish News Story
        var news = await (await alphaClient.PostAsJsonAsync(
            "/api/v1/website/cms/content",
            new UpsertWebsiteContentRequest(
                null, WebsiteContentType.News, "robotics-summit-2027",
                "National Robotics Summit Hosted on Campus",
                "Over 40 university teams competed.",
                "Full event coverage and winners.",
                "Campus News", null, null, null, "Main Auditorium", true, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<WebsiteContentItemDto>(JsonOptions);
        (await alphaClient.PostAsJsonAsync(
            $"/api/v1/website/cms/content/{news!.Id}/workflow",
            new ContentWorkflowTransitionRequest(null, "Publish", null))).StatusCode.ShouldBe(HttpStatusCode.OK);

        // 5. Upload Photo Media & Download Center PDF via multipart
        using (var photoForm = new MultipartFormDataContent())
        {
            photoForm.Add(new StringContent("Convocation Hall"), "title");
            photoForm.Add(new StringContent("Campus"), "albumName");
            photoForm.Add(new StringContent("Exterior of convocation hall"), "altText");
            photoForm.Add(new StringContent("1"), "displayOrder");
            photoForm.Add(new StringContent("true"), "isFeatured");
            photoForm.Add(new StringContent("true"), "isPublished");
            var pngBytes = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            pngBytes.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            photoForm.Add(pngBytes, "file", "campus.png");
            (await alphaClient.PostAsync("/api/v1/website/cms/media/upload", photoForm)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        WebsiteDownloadItemDto uploadedPdf;
        using (var dlForm = new MultipartFormDataContent())
        {
            dlForm.Add(new StringContent("Prospectus 2027"), "title");
            dlForm.Add(new StringContent("Admissions"), "category");
            dlForm.Add(new StringContent("1"), "displayOrder");
            dlForm.Add(new StringContent("true"), "isPublished");
            var pdfBytes = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<<>>\nendobj\ntrailer\n<<>>\n%%EOF"));
            pdfBytes.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            dlForm.Add(pdfBytes, "file", "prospectus-2027.pdf");
            var dlResp = await alphaClient.PostAsync("/api/v1/website/cms/downloads/upload", dlForm);
            dlResp.StatusCode.ShouldBe(HttpStatusCode.Created);
            uploadedPdf = (await dlResp.Content.ReadFromJsonAsync<WebsiteDownloadItemDto>(JsonOptions))!;
        }

        // 6. Verify Public Website Aggregation, Public Download Counter, Contact Form & XML Sitemap
        var directory = await anonClient.GetFromJsonAsync<List<PublicWebsiteDirectoryItemDto>>("/api/v1/public/website/colleges", JsonOptions);
        directory!.ShouldContain(d => d.Slug == collegeA.Slug);

        var publicSite = await anonClient.GetFromJsonAsync<PublicCollegeWebsiteDto>($"/api/v1/public/website/{collegeA.Slug}", JsonOptions);
        publicSite.ShouldNotBeNull();
        publicSite.Departments.ShouldContain(d => d.Name == "Artificial Intelligence");
        publicSite.Courses.ShouldContain(c => c.Code == "AI401");
        publicSite.Pages.ShouldContain(p => p.Slug == createdPage.Slug);
        publicSite.News.ShouldContain(n => n.Slug == "robotics-summit-2027");
        publicSite.PhotoGallery.Count.ShouldBeGreaterThanOrEqualTo(1);
        publicSite.Downloads.Count.ShouldBeGreaterThanOrEqualTo(1);

        var downloadResp = await anonClient.GetAsync($"/api/v1/public/website/{collegeA.Slug}/downloads/{uploadedPdf.Id}/file");
        downloadResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await downloadResp.Content.ReadAsByteArrayAsync()).Length.ShouldBeGreaterThan(10);

        var contactPost = await anonClient.PostAsJsonAsync(
            $"/api/v1/public/website/{collegeA.Slug}/contact",
            new SubmitContactFormRequest(
                "Samira Khan", "samira@applicant.org", "+1-206-555-0192",
                "AI Scholarship Details", "Artificial Intelligence",
                "Could you share merit scholarship deadlines for B.Tech Machine Learning?"));
        contactPost.StatusCode.ShouldBe(HttpStatusCode.Created);

        var sitemapResp = await anonClient.GetAsync($"/api/v1/public/website/{collegeA.Slug}/sitemap.xml");
        sitemapResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var sitemapXml = await sitemapResp.Content.ReadAsStringAsync();
        sitemapXml.ShouldContain("<urlset");
        sitemapXml.ShouldContain($"/site/{collegeA.Slug}/p/{createdPage.Slug}");
        sitemapXml.ShouldContain("robotics-summit-2027");

        // 7. Admin triages inquiry & verify Strict Tenant Isolation (Beta cannot read Alpha pages or contacts)
        var alphaContacts = await alphaClient.GetFromJsonAsync<List<WebsiteContactSubmissionDto>>("/api/v1/website/cms/contacts", JsonOptions);
        var inquiry = alphaContacts!.Single(c => c.Email == "samira@applicant.org");
        (await alphaClient.PutAsJsonAsync(
            $"/api/v1/website/cms/contacts/{inquiry.Id}",
            new UpdateContactSubmissionRequest(null, ContactInquiryStatus.Resolved, "owner.web17a@alpha.edu", "Emailed scholarship brochure."))).StatusCode.ShouldBe(HttpStatusCode.OK);

        var betaPages = await betaClient.GetFromJsonAsync<List<WebsitePageDto>>("/api/v1/website/cms/pages", JsonOptions);
        betaPages!.ShouldNotContain(p => p.Id == createdPage.Id);

        var betaContacts = await betaClient.GetFromJsonAsync<List<WebsiteContactSubmissionDto>>("/api/v1/website/cms/contacts", JsonOptions);
        betaContacts!.ShouldNotContain(c => c.Id == inquiry.Id);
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
