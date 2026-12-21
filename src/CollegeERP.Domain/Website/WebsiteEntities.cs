using System.Text.RegularExpressions;
using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Website;

public static partial class WebsiteSlugHelper
{
    [GeneratedRegex("[^a-z0-9-]+", RegexOptions.Compiled)]
    private static partial Regex NonSlugRegex();

    [GeneratedRegex("-{2,}", RegexOptions.Compiled)]
    private static partial Regex MultiHyphenRegex();

    public static string Normalize(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "page";
        }

        var lower = raw.Trim().ToLowerInvariant().Replace(' ', '-').Replace('_', '-');
        var cleaned = NonSlugRegex().Replace(lower, "-");
        cleaned = MultiHyphenRegex().Replace(cleaned, "-").Trim('-');
        return string.IsNullOrWhiteSpace(cleaned) ? "page" : cleaned[..Math.Min(cleaned.Length, 120)];
    }
}

public sealed class WebsiteSiteConfiguration : AuditableEntity<Guid>, ITenantEntity
{
    private WebsiteSiteConfiguration() { }

    public Guid TenantId { get; private set; }
    public bool IsPublished { get; private set; }
    public string SiteTitle { get; private set; } = string.Empty;
    public string Tagline { get; private set; } = string.Empty;
    public string HeroBadge { get; private set; } = "Admissions Open";
    public string HeroHeadline { get; private set; } = string.Empty;
    public string HeroSubheadline { get; private set; } = string.Empty;
    public string HeroCtaText { get; private set; } = "Apply for Admission";
    public string HeroCtaUrl { get; private set; } = string.Empty;
    public string SecondaryCtaText { get; private set; } = "Explore Programs";
    public string SecondaryCtaUrl { get; private set; } = "#courses";
    public string? HeroImageUrl { get; private set; }
    public string AboutSummary { get; private set; } = string.Empty;
    public string VisionStatement { get; private set; } = string.Empty;
    public string MissionStatement { get; private set; } = string.Empty;
    public string? PrincipalMessage { get; private set; }
    public string? PrincipalName { get; private set; }
    public string PrimaryColor { get; private set; } = "#2563eb";
    public string SecondaryColor { get; private set; } = "#0ea5e9";
    public string AccentColor { get; private set; } = "#10b981";
    public string FontFamily { get; private set; } = "Inter";
    public bool ShowAdmissionsBanner { get; private set; } = true;
    public string? AdmissionsBannerText { get; private set; }
    public string? FooterAboutText { get; private set; }
    public string? ContactAddressOverride { get; private set; }
    public string? ContactEmailOverride { get; private set; }
    public string? ContactPhoneOverride { get; private set; }
    public string SocialLinksJson { get; private set; } = "[]";
    public string SeoTitleTemplate { get; private set; } = "{page} • {site}";
    public string MetaDescription { get; private set; } = string.Empty;
    public string MetaKeywords { get; private set; } = string.Empty;
    public string? OgImageUrl { get; private set; }
    public string? CanonicalBaseUrl { get; private set; }
    public bool RobotsIndex { get; private set; } = true;
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public string? PublishedBy { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WebsiteSiteConfiguration CreateDefault(
        Guid tenantId,
        string collegeName,
        string collegeSlug,
        string primaryColor,
        string secondaryColor,
        string accentColor)
    {
        var name = string.IsNullOrWhiteSpace(collegeName) ? "College Campus" : collegeName.Trim();
        var slug = WebsiteSlugHelper.Normalize(collegeSlug);
        return new WebsiteSiteConfiguration
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            IsPublished = false,
            SiteTitle = name,
            Tagline = $"Academic Excellence & Career Innovation at {name}",
            HeroBadge = "Admissions & Academic Showcase",
            HeroHeadline = $"Shape Your Future at {name}",
            HeroSubheadline = "Accredited undergraduate and postgraduate programs, dedicated research faculty, vibrant campus life, and verified placement outcomes.",
            HeroCtaText = "Apply for Admission",
            HeroCtaUrl = $"/admissions/portal/{slug}",
            SecondaryCtaText = "Explore Courses",
            SecondaryCtaUrl = "#courses",
            AboutSummary = $"{name} delivers multidisciplinary higher education backed by modern laboratories, faculty mentorship, and industry-aligned curricula.",
            VisionStatement = "To cultivate ethical leaders, researchers, and innovators who transform global communities.",
            MissionStatement = "Deliver accessible, rigorous academic programs powered by experiential learning, inclusive campus ecosystems, and strong industry partnerships.",
            PrimaryColor = NormalizeColor(primaryColor, "#2563eb"),
            SecondaryColor = NormalizeColor(secondaryColor, "#0ea5e9"),
            AccentColor = NormalizeColor(accentColor, "#10b981"),
            FontFamily = "Inter",
            ShowAdmissionsBanner = true,
            AdmissionsBannerText = $"Applications open for upcoming cohorts at {name}. Track applications online anytime.",
            FooterAboutText = $"Official institutional portal for {name}. Powered by CollegeERP.",
            SocialLinksJson = "[]",
            SeoTitleTemplate = $"{{page}} • {name}",
            MetaDescription = $"Explore departments, courses, faculty, admissions, placements, news, and downloads at {name}.",
            MetaKeywords = $"{name}, admissions, courses, departments, placements, faculty",
            RobotsIndex = true
        };
    }

    public void Update(
        string siteTitle,
        string tagline,
        string heroBadge,
        string heroHeadline,
        string heroSubheadline,
        string heroCtaText,
        string heroCtaUrl,
        string secondaryCtaText,
        string secondaryCtaUrl,
        string? heroImageUrl,
        string aboutSummary,
        string visionStatement,
        string missionStatement,
        string? principalMessage,
        string? principalName,
        string primaryColor,
        string secondaryColor,
        string accentColor,
        string fontFamily,
        bool showAdmissionsBanner,
        string? admissionsBannerText,
        string? footerAboutText,
        string? contactAddressOverride,
        string? contactEmailOverride,
        string? contactPhoneOverride,
        string socialLinksJson,
        string seoTitleTemplate,
        string metaDescription,
        string metaKeywords,
        string? ogImageUrl,
        string? canonicalBaseUrl,
        bool robotsIndex)
    {
        SiteTitle = siteTitle.Trim();
        Tagline = tagline.Trim();
        HeroBadge = heroBadge.Trim();
        HeroHeadline = heroHeadline.Trim();
        HeroSubheadline = heroSubheadline.Trim();
        HeroCtaText = heroCtaText.Trim();
        HeroCtaUrl = heroCtaUrl.Trim();
        SecondaryCtaText = secondaryCtaText.Trim();
        SecondaryCtaUrl = secondaryCtaUrl.Trim();
        HeroImageUrl = TrimOrNull(heroImageUrl);
        AboutSummary = aboutSummary.Trim();
        VisionStatement = visionStatement.Trim();
        MissionStatement = missionStatement.Trim();
        PrincipalMessage = TrimOrNull(principalMessage);
        PrincipalName = TrimOrNull(principalName);
        PrimaryColor = NormalizeColor(primaryColor, PrimaryColor);
        SecondaryColor = NormalizeColor(secondaryColor, SecondaryColor);
        AccentColor = NormalizeColor(accentColor, AccentColor);
        FontFamily = string.IsNullOrWhiteSpace(fontFamily) ? "Inter" : fontFamily.Trim();
        ShowAdmissionsBanner = showAdmissionsBanner;
        AdmissionsBannerText = TrimOrNull(admissionsBannerText);
        FooterAboutText = TrimOrNull(footerAboutText);
        ContactAddressOverride = TrimOrNull(contactAddressOverride);
        ContactEmailOverride = TrimOrNull(contactEmailOverride);
        ContactPhoneOverride = TrimOrNull(contactPhoneOverride);
        SocialLinksJson = string.IsNullOrWhiteSpace(socialLinksJson) ? "[]" : socialLinksJson.Trim();
        SeoTitleTemplate = string.IsNullOrWhiteSpace(seoTitleTemplate) ? "{page} • {site}" : seoTitleTemplate.Trim();
        MetaDescription = metaDescription.Trim();
        MetaKeywords = metaKeywords.Trim();
        OgImageUrl = TrimOrNull(ogImageUrl);
        CanonicalBaseUrl = TrimOrNull(canonicalBaseUrl);
        RobotsIndex = robotsIndex;
    }

    public void SetPublished(bool isPublished, string actor, DateTimeOffset now)
    {
        IsPublished = isPublished;
        if (isPublished)
        {
            PublishedAtUtc = now;
            PublishedBy = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        }
    }

    private static string? TrimOrNull(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static string NormalizeColor(string? v, string fallback)
        => !string.IsNullOrWhiteSpace(v) && v.Trim().Length == 7 && v.Trim()[0] == '#'
            ? v.Trim().ToLowerInvariant()
            : fallback;
}

public sealed class WebsiteNavigationItem : AuditableEntity<Guid>, ITenantEntity
{
    private WebsiteNavigationItem() { }

    public Guid TenantId { get; private set; }
    public WebsiteNavLocation Location { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public string UrlOrSlug { get; private set; } = string.Empty;
    public bool IsExternal { get; private set; }
    public bool OpenInNewTab { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsVisible { get; private set; } = true;
    public string? SectionGroup { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WebsiteNavigationItem Create(
        Guid tenantId,
        WebsiteNavLocation location,
        string label,
        string urlOrSlug,
        bool isExternal,
        bool openInNewTab,
        int displayOrder,
        bool isVisible,
        string? sectionGroup) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Location = location,
        Label = label.Trim(),
        UrlOrSlug = urlOrSlug.Trim(),
        IsExternal = isExternal,
        OpenInNewTab = openInNewTab,
        DisplayOrder = Math.Max(0, displayOrder),
        IsVisible = isVisible,
        SectionGroup = string.IsNullOrWhiteSpace(sectionGroup) ? null : sectionGroup.Trim()
    };

    public void Update(
        WebsiteNavLocation location,
        string label,
        string urlOrSlug,
        bool isExternal,
        bool openInNewTab,
        int displayOrder,
        bool isVisible,
        string? sectionGroup)
    {
        Location = location;
        Label = label.Trim();
        UrlOrSlug = urlOrSlug.Trim();
        IsExternal = isExternal;
        OpenInNewTab = openInNewTab;
        DisplayOrder = Math.Max(0, displayOrder);
        IsVisible = isVisible;
        SectionGroup = string.IsNullOrWhiteSpace(sectionGroup) ? null : sectionGroup.Trim();
    }
}

public sealed class WebsitePage : AuditableEntity<Guid>, ITenantEntity
{
    private WebsitePage() { }

    public Guid TenantId { get; private set; }
    public string Slug { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public string BodyMarkdown { get; private set; } = string.Empty;
    public string? HeroImageUrl { get; private set; }
    public string TemplateKey { get; private set; } = "standard";
    public int DisplayOrder { get; private set; }
    public WebsitePublishStatus Status { get; private set; } = WebsitePublishStatus.Draft;
    public string? MetaTitle { get; private set; }
    public string? MetaDescription { get; private set; }
    public string? MetaKeywords { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public string? PublishedBy { get; private set; }
    public string? ReviewedBy { get; private set; }
    public string? ReviewNotes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WebsitePage Create(
        Guid tenantId,
        string slug,
        string title,
        string summary,
        string bodyMarkdown,
        string? heroImageUrl,
        string templateKey,
        int displayOrder,
        string? metaTitle,
        string? metaDescription,
        string? metaKeywords) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Slug = WebsiteSlugHelper.Normalize(slug),
        Title = title.Trim(),
        Summary = summary.Trim(),
        BodyMarkdown = bodyMarkdown.Trim(),
        HeroImageUrl = string.IsNullOrWhiteSpace(heroImageUrl) ? null : heroImageUrl.Trim(),
        TemplateKey = string.IsNullOrWhiteSpace(templateKey) ? "standard" : templateKey.Trim().ToLowerInvariant(),
        DisplayOrder = Math.Max(0, displayOrder),
        Status = WebsitePublishStatus.Draft,
        MetaTitle = string.IsNullOrWhiteSpace(metaTitle) ? null : metaTitle.Trim(),
        MetaDescription = string.IsNullOrWhiteSpace(metaDescription) ? null : metaDescription.Trim(),
        MetaKeywords = string.IsNullOrWhiteSpace(metaKeywords) ? null : metaKeywords.Trim()
    };

    public void UpdateDetails(
        string slug,
        string title,
        string summary,
        string bodyMarkdown,
        string? heroImageUrl,
        string templateKey,
        int displayOrder,
        string? metaTitle,
        string? metaDescription,
        string? metaKeywords)
    {
        Slug = WebsiteSlugHelper.Normalize(slug);
        Title = title.Trim();
        Summary = summary.Trim();
        BodyMarkdown = bodyMarkdown.Trim();
        HeroImageUrl = string.IsNullOrWhiteSpace(heroImageUrl) ? null : heroImageUrl.Trim();
        TemplateKey = string.IsNullOrWhiteSpace(templateKey) ? "standard" : templateKey.Trim().ToLowerInvariant();
        DisplayOrder = Math.Max(0, displayOrder);
        MetaTitle = string.IsNullOrWhiteSpace(metaTitle) ? null : metaTitle.Trim();
        MetaDescription = string.IsNullOrWhiteSpace(metaDescription) ? null : metaDescription.Trim();
        MetaKeywords = string.IsNullOrWhiteSpace(metaKeywords) ? null : metaKeywords.Trim();
    }

    public void SubmitForReview(string? notes = null)
    {
        if (Status == WebsitePublishStatus.Archived)
        {
            throw new InvalidOperationException("Archived pages cannot be submitted for review directly. Restore to draft first.");
        }

        Status = WebsitePublishStatus.InReview;
        ReviewNotes = string.IsNullOrWhiteSpace(notes) ? ReviewNotes : notes.Trim();
    }

    public void Publish(string actor, DateTimeOffset now, string? notes = null)
    {
        Status = WebsitePublishStatus.Published;
        PublishedAtUtc = now;
        PublishedBy = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        ReviewedBy = PublishedBy;
        if (!string.IsNullOrWhiteSpace(notes)) ReviewNotes = notes.Trim();
    }

    public void RejectToDraft(string reviewer, string? notes)
    {
        Status = WebsitePublishStatus.Draft;
        ReviewedBy = string.IsNullOrWhiteSpace(reviewer) ? "reviewer" : reviewer.Trim();
        ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Archive(string actor, DateTimeOffset now, string? notes = null)
    {
        Status = WebsitePublishStatus.Archived;
        ReviewedBy = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        if (!string.IsNullOrWhiteSpace(notes)) ReviewNotes = notes.Trim();
        PublishedAtUtc ??= now;
    }
}

public sealed class WebsiteContentItem : AuditableEntity<Guid>, ITenantEntity
{
    private WebsiteContentItem() { }

    public Guid TenantId { get; private set; }
    public WebsiteContentType ContentType { get; private set; }
    public string Slug { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public string BodyMarkdown { get; private set; } = string.Empty;
    public string? CategoryTag { get; private set; }
    public string? CoverImageUrl { get; private set; }
    public DateTimeOffset? EventStartUtc { get; private set; }
    public DateTimeOffset? EventEndUtc { get; private set; }
    public string? EventLocation { get; private set; }
    public bool IsFeatured { get; private set; }
    public WebsitePublishStatus Status { get; private set; } = WebsitePublishStatus.Draft;
    public string? MetaTitle { get; private set; }
    public string? MetaDescription { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public string? PublishedBy { get; private set; }
    public string? ReviewedBy { get; private set; }
    public string? ReviewNotes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WebsiteContentItem Create(
        Guid tenantId,
        WebsiteContentType contentType,
        string slug,
        string title,
        string summary,
        string bodyMarkdown,
        string? categoryTag,
        string? coverImageUrl,
        DateTimeOffset? eventStartUtc,
        DateTimeOffset? eventEndUtc,
        string? eventLocation,
        bool isFeatured,
        string? metaTitle,
        string? metaDescription) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ContentType = contentType,
        Slug = WebsiteSlugHelper.Normalize(slug),
        Title = title.Trim(),
        Summary = summary.Trim(),
        BodyMarkdown = bodyMarkdown.Trim(),
        CategoryTag = string.IsNullOrWhiteSpace(categoryTag) ? null : categoryTag.Trim(),
        CoverImageUrl = string.IsNullOrWhiteSpace(coverImageUrl) ? null : coverImageUrl.Trim(),
        EventStartUtc = eventStartUtc,
        EventEndUtc = eventEndUtc,
        EventLocation = string.IsNullOrWhiteSpace(eventLocation) ? null : eventLocation.Trim(),
        IsFeatured = isFeatured,
        Status = WebsitePublishStatus.Draft,
        MetaTitle = string.IsNullOrWhiteSpace(metaTitle) ? null : metaTitle.Trim(),
        MetaDescription = string.IsNullOrWhiteSpace(metaDescription) ? null : metaDescription.Trim()
    };

    public void UpdateDetails(
        WebsiteContentType contentType,
        string slug,
        string title,
        string summary,
        string bodyMarkdown,
        string? categoryTag,
        string? coverImageUrl,
        DateTimeOffset? eventStartUtc,
        DateTimeOffset? eventEndUtc,
        string? eventLocation,
        bool isFeatured,
        string? metaTitle,
        string? metaDescription)
    {
        ContentType = contentType;
        Slug = WebsiteSlugHelper.Normalize(slug);
        Title = title.Trim();
        Summary = summary.Trim();
        BodyMarkdown = bodyMarkdown.Trim();
        CategoryTag = string.IsNullOrWhiteSpace(categoryTag) ? null : categoryTag.Trim();
        CoverImageUrl = string.IsNullOrWhiteSpace(coverImageUrl) ? null : coverImageUrl.Trim();
        EventStartUtc = eventStartUtc;
        EventEndUtc = eventEndUtc;
        EventLocation = string.IsNullOrWhiteSpace(eventLocation) ? null : eventLocation.Trim();
        IsFeatured = isFeatured;
        MetaTitle = string.IsNullOrWhiteSpace(metaTitle) ? null : metaTitle.Trim();
        MetaDescription = string.IsNullOrWhiteSpace(metaDescription) ? null : metaDescription.Trim();
    }

    public void SubmitForReview(string? notes = null)
    {
        if (Status == WebsitePublishStatus.Archived)
        {
            throw new InvalidOperationException("Archived items cannot be submitted for review directly. Send back to draft first.");
        }

        Status = WebsitePublishStatus.InReview;
        ReviewNotes = string.IsNullOrWhiteSpace(notes) ? ReviewNotes : notes.Trim();
    }

    public void Publish(string actor, DateTimeOffset now, string? notes = null)
    {
        Status = WebsitePublishStatus.Published;
        PublishedAtUtc = now;
        PublishedBy = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        ReviewedBy = PublishedBy;
        if (!string.IsNullOrWhiteSpace(notes)) ReviewNotes = notes.Trim();
    }

    public void RejectToDraft(string reviewer, string? notes)
    {
        Status = WebsitePublishStatus.Draft;
        ReviewedBy = string.IsNullOrWhiteSpace(reviewer) ? "reviewer" : reviewer.Trim();
        ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Archive(string actor, DateTimeOffset now, string? notes = null)
    {
        Status = WebsitePublishStatus.Archived;
        ReviewedBy = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        if (!string.IsNullOrWhiteSpace(notes)) ReviewNotes = notes.Trim();
        PublishedAtUtc ??= now;
    }
}

public sealed class WebsiteMediaItem : AuditableEntity<Guid>, ITenantEntity
{
    private WebsiteMediaItem() { }

    public Guid TenantId { get; private set; }
    public WebsiteMediaType MediaType { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string AlbumName { get; private set; } = "Campus Life";
    public string AltText { get; private set; } = string.Empty;
    public string? MediaUrl { get; private set; }
    public string? ThumbnailUrl { get; private set; }
    public string? StorageKey { get; private set; }
    public string? FileName { get; private set; }
    public string? ContentType { get; private set; }
    public long FileSizeBytes { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsFeatured { get; private set; }
    public bool IsPublished { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WebsiteMediaItem Create(
        Guid tenantId,
        WebsiteMediaType mediaType,
        string title,
        string? description,
        string albumName,
        string altText,
        string? mediaUrl,
        string? thumbnailUrl,
        string? storageKey,
        string? fileName,
        string? contentType,
        long fileSizeBytes,
        int displayOrder,
        bool isFeatured,
        bool isPublished,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        MediaType = mediaType,
        Title = title.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        AlbumName = string.IsNullOrWhiteSpace(albumName) ? "Campus Life" : albumName.Trim(),
        AltText = string.IsNullOrWhiteSpace(altText) ? title.Trim() : altText.Trim(),
        MediaUrl = string.IsNullOrWhiteSpace(mediaUrl) ? null : mediaUrl.Trim(),
        ThumbnailUrl = string.IsNullOrWhiteSpace(thumbnailUrl) ? null : thumbnailUrl.Trim(),
        StorageKey = storageKey,
        FileName = fileName,
        ContentType = contentType,
        FileSizeBytes = Math.Max(0, fileSizeBytes),
        DisplayOrder = Math.Max(0, displayOrder),
        IsFeatured = isFeatured,
        IsPublished = isPublished,
        PublishedAtUtc = isPublished ? now : null
    };

    public void Update(
        WebsiteMediaType mediaType,
        string title,
        string? description,
        string albumName,
        string altText,
        string? mediaUrl,
        string? thumbnailUrl,
        int displayOrder,
        bool isFeatured,
        bool isPublished,
        DateTimeOffset now)
    {
        MediaType = mediaType;
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        AlbumName = string.IsNullOrWhiteSpace(albumName) ? "Campus Life" : albumName.Trim();
        AltText = string.IsNullOrWhiteSpace(altText) ? title.Trim() : altText.Trim();
        if (!string.IsNullOrWhiteSpace(mediaUrl) || string.IsNullOrWhiteSpace(StorageKey))
        {
            MediaUrl = string.IsNullOrWhiteSpace(mediaUrl) ? null : mediaUrl.Trim();
        }
        ThumbnailUrl = string.IsNullOrWhiteSpace(thumbnailUrl) ? null : thumbnailUrl.Trim();
        DisplayOrder = Math.Max(0, displayOrder);
        IsFeatured = isFeatured;
        IsPublished = isPublished;
        if (isPublished && PublishedAtUtc is null) PublishedAtUtc = now;
    }
}

public sealed class WebsiteDownloadItem : AuditableEntity<Guid>, ITenantEntity
{
    private WebsiteDownloadItem() { }

    public Guid TenantId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Category { get; private set; } = "Prospectus & Forms";
    public string? Description { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = "application/pdf";
    public long FileSizeBytes { get; private set; }
    public string? StorageKey { get; private set; }
    public string? ExternalUrl { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsPublished { get; private set; }
    public int DownloadCount { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WebsiteDownloadItem Create(
        Guid tenantId,
        string title,
        string category,
        string? description,
        string fileName,
        string contentType,
        long fileSizeBytes,
        string? storageKey,
        string? externalUrl,
        int displayOrder,
        bool isPublished,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Title = title.Trim(),
        Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        FileName = fileName.Trim(),
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
        FileSizeBytes = Math.Max(0, fileSizeBytes),
        StorageKey = storageKey,
        ExternalUrl = string.IsNullOrWhiteSpace(externalUrl) ? null : externalUrl.Trim(),
        DisplayOrder = Math.Max(0, displayOrder),
        IsPublished = isPublished,
        PublishedAtUtc = isPublished ? now : null
    };

    public void Update(
        string title,
        string category,
        string? description,
        string? externalUrl,
        int displayOrder,
        bool isPublished,
        DateTimeOffset now)
    {
        Title = title.Trim();
        Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (!string.IsNullOrWhiteSpace(externalUrl) || string.IsNullOrWhiteSpace(StorageKey))
        {
            ExternalUrl = string.IsNullOrWhiteSpace(externalUrl) ? null : externalUrl.Trim();
        }
        DisplayOrder = Math.Max(0, displayOrder);
        IsPublished = isPublished;
        if (isPublished && PublishedAtUtc is null) PublishedAtUtc = now;
    }

    public void IncrementDownloadCount() => DownloadCount++;
}

public sealed class WebsiteContactSubmission : AuditableEntity<Guid>, ITenantEntity
{
    private WebsiteContactSubmission() { }

    public Guid TenantId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string? DepartmentInterest { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public ContactInquiryStatus Status { get; private set; } = ContactInquiryStatus.New;
    public string? AssignedToEmail { get; private set; }
    public string? ResponseNotes { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public string? SourceIpAddress { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static WebsiteContactSubmission Create(
        Guid tenantId,
        string fullName,
        string email,
        string? phoneNumber,
        string subject,
        string? departmentInterest,
        string message,
        string? sourceIpAddress) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FullName = fullName.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
        Subject = subject.Trim(),
        DepartmentInterest = string.IsNullOrWhiteSpace(departmentInterest) ? null : departmentInterest.Trim(),
        Message = message.Trim(),
        Status = ContactInquiryStatus.New,
        SourceIpAddress = sourceIpAddress
    };

    public void UpdateTriage(
        ContactInquiryStatus status,
        string? assignedToEmail,
        string? responseNotes,
        DateTimeOffset now)
    {
        Status = status;
        AssignedToEmail = string.IsNullOrWhiteSpace(assignedToEmail) ? null : assignedToEmail.Trim().ToLowerInvariant();
        ResponseNotes = string.IsNullOrWhiteSpace(responseNotes) ? null : responseNotes.Trim();
        if (status == ContactInquiryStatus.Resolved)
        {
            ResolvedAtUtc ??= now;
        }
    }
}
