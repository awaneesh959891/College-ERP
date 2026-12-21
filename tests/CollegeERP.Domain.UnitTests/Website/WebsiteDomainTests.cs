using CollegeERP.Domain.Website;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Website;

public sealed class WebsiteDomainTests
{
    [Fact]
    public void PageWorkflow_TransitionsCleanlyAndNormalizesSlug()
    {
        var page = WebsitePage.Create(
            Guid.NewGuid(),
            "  About  Research_Center!! ",
            "Research & Innovation",
            "Campus research hubs",
            "# Research Centers\nDetails here.",
            null,
            "standard",
            2,
            null,
            null,
            null);

        Assert.Equal("about-research-center", page.Slug);
        Assert.Equal(WebsitePublishStatus.Draft, page.Status);

        page.SubmitForReview("Ready for dean review");
        Assert.Equal(WebsitePublishStatus.InReview, page.Status);

        var now = DateTimeOffset.UtcNow;
        page.Publish("dean@college.edu", now, "Approved");
        Assert.Equal(WebsitePublishStatus.Published, page.Status);
        Assert.Equal("dean@college.edu", page.PublishedBy);
        Assert.Equal(now, page.PublishedAtUtc);

        page.Archive("dean@college.edu", now.AddMinutes(5));
        Assert.Equal(WebsitePublishStatus.Archived, page.Status);
        Assert.Throws<InvalidOperationException>(() => page.SubmitForReview());

        page.RejectToDraft("dean@college.edu", "Reopen for fall edits");
        Assert.Equal(WebsitePublishStatus.Draft, page.Status);
    }

    [Fact]
    public void DownloadItem_IncrementsDownloadCountAndSiteConfigPublishes()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var cfg = WebsiteSiteConfiguration.CreateDefault(tenantId, "Horizon Institute", "horizon-inst", "#1d4ed8", "#0284c7", "#059669");
        Assert.False(cfg.IsPublished);
        Assert.Equal("/admissions/portal/horizon-inst", cfg.HeroCtaUrl);

        cfg.SetPublished(true, "admin@horizon.edu", now);
        Assert.True(cfg.IsPublished);
        Assert.Equal("admin@horizon.edu", cfg.PublishedBy);

        var download = WebsiteDownloadItem.Create(
            tenantId,
            "Prospectus 2027",
            "Admissions",
            "Official brochure",
            "prospectus.pdf",
            "application/pdf",
            2048,
            "tenant/website-downloads/prospectus.pdf",
            null,
            1,
            true,
            now);

        Assert.Equal(0, download.DownloadCount);
        download.IncrementDownloadCount();
        download.IncrementDownloadCount();
        Assert.Equal(2, download.DownloadCount);
    }

    [Fact]
    public void ContactSubmission_UpdatesTriageAndResolutionTimestamp()
    {
        var submission = WebsiteContactSubmission.Create(
            Guid.NewGuid(),
            "Priya Nair",
            "PRIYA@example.com",
            "+1-555-0199",
            "CSE Admissions Inquiry",
            "Computer Science",
            "Please share scholarship timelines for Fall 2027.",
            "127.0.0.1");

        Assert.Equal(ContactInquiryStatus.New, submission.Status);
        Assert.Equal("priya@example.com", submission.Email);

        var resolvedAt = DateTimeOffset.UtcNow;
        submission.UpdateTriage(ContactInquiryStatus.Resolved, "admissions@college.edu", "Sent scholarship PDF link.", resolvedAt);
        Assert.Equal(ContactInquiryStatus.Resolved, submission.Status);
        Assert.Equal("admissions@college.edu", submission.AssignedToEmail);
        Assert.Equal(resolvedAt, submission.ResolvedAtUtc);
    }
}
