using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Website.Abstractions;
using CollegeERP.Application.Website.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Domain.Website;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Website.Services;

internal static class WebsiteCmsMapper
{
    public static WebsiteSiteConfigDto ToConfigDto(WebsiteSiteConfiguration cfg, College college) => new(
        cfg.Id,
        college.Id,
        college.Slug,
        college.Name,
        cfg.IsPublished,
        cfg.SiteTitle,
        cfg.Tagline,
        cfg.HeroBadge,
        cfg.HeroHeadline,
        cfg.HeroSubheadline,
        cfg.HeroCtaText,
        cfg.HeroCtaUrl,
        cfg.SecondaryCtaText,
        cfg.SecondaryCtaUrl,
        cfg.HeroImageUrl,
        cfg.AboutSummary,
        cfg.VisionStatement,
        cfg.MissionStatement,
        cfg.PrincipalMessage,
        cfg.PrincipalName,
        cfg.PrimaryColor,
        cfg.SecondaryColor,
        cfg.AccentColor,
        cfg.FontFamily,
        cfg.ShowAdmissionsBanner,
        cfg.AdmissionsBannerText,
        cfg.FooterAboutText,
        cfg.ContactAddressOverride,
        cfg.ContactEmailOverride,
        cfg.ContactPhoneOverride,
        cfg.SocialLinksJson,
        cfg.SeoTitleTemplate,
        cfg.MetaDescription,
        cfg.MetaKeywords,
        cfg.OgImageUrl,
        cfg.CanonicalBaseUrl,
        cfg.RobotsIndex,
        cfg.PublishedAtUtc,
        cfg.PublishedBy,
        cfg.UpdatedAtUtc ?? cfg.CreatedAtUtc);

    public static WebsiteNavigationItemDto ToNavDto(WebsiteNavigationItem item) => new(
        item.Id,
        item.Location,
        item.Label,
        item.UrlOrSlug,
        item.IsExternal,
        item.OpenInNewTab,
        item.DisplayOrder,
        item.IsVisible,
        item.SectionGroup);

    public static WebsitePageDto ToPageDto(WebsitePage page) => new(
        page.Id,
        page.Slug,
        page.Title,
        page.Summary,
        page.BodyMarkdown,
        page.HeroImageUrl,
        page.TemplateKey,
        page.DisplayOrder,
        page.Status,
        page.MetaTitle,
        page.MetaDescription,
        page.MetaKeywords,
        page.PublishedAtUtc,
        page.PublishedBy,
        page.ReviewedBy,
        page.ReviewNotes,
        page.UpdatedAtUtc ?? page.CreatedAtUtc);

    public static WebsiteContentItemDto ToContentDto(WebsiteContentItem item) => new(
        item.Id,
        item.ContentType,
        item.Slug,
        item.Title,
        item.Summary,
        item.BodyMarkdown,
        item.CategoryTag,
        item.CoverImageUrl,
        item.EventStartUtc,
        item.EventEndUtc,
        item.EventLocation,
        item.IsFeatured,
        item.Status,
        item.MetaTitle,
        item.MetaDescription,
        item.PublishedAtUtc,
        item.PublishedBy,
        item.ReviewedBy,
        item.ReviewNotes,
        item.UpdatedAtUtc ?? item.CreatedAtUtc);

    public static WebsiteMediaItemDto ToMediaDto(WebsiteMediaItem item) => new(
        item.Id,
        item.MediaType,
        item.Title,
        item.Description,
        item.AlbumName,
        item.AltText,
        item.MediaUrl,
        item.ThumbnailUrl,
        !string.IsNullOrWhiteSpace(item.StorageKey),
        item.FileName,
        item.ContentType,
        item.FileSizeBytes,
        item.DisplayOrder,
        item.IsFeatured,
        item.IsPublished,
        item.PublishedAtUtc);

    public static WebsiteDownloadItemDto ToDownloadDto(WebsiteDownloadItem item) => new(
        item.Id,
        item.Title,
        item.Category,
        item.Description,
        item.FileName,
        item.ContentType,
        item.FileSizeBytes,
        !string.IsNullOrWhiteSpace(item.StorageKey),
        item.ExternalUrl,
        item.DisplayOrder,
        item.IsPublished,
        item.DownloadCount,
        item.PublishedAtUtc);

    public static WebsiteContactSubmissionDto ToContactDto(WebsiteContactSubmission item) => new(
        item.Id,
        item.FullName,
        item.Email,
        item.PhoneNumber,
        item.Subject,
        item.DepartmentInterest,
        item.Message,
        item.Status,
        item.AssignedToEmail,
        item.ResponseNotes,
        item.CreatedAtUtc,
        item.ResolvedAtUtc);

    public static async Task<IReadOnlyList<SitemapUrlEntryDto>> BuildSitemapEntriesAsync(
        CollegeErpDbContext dbContext,
        College college,
        WebsiteSiteConfiguration cfg,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        var origin = !string.IsNullOrWhiteSpace(cfg.CanonicalBaseUrl)
            ? cfg.CanonicalBaseUrl.TrimEnd('/')
            : baseUrl.TrimEnd('/');
        var prefix = $"{origin}/site/{college.Slug}";

        var list = new List<SitemapUrlEntryDto>
        {
            new(prefix, "daily", "1.0", cfg.UpdatedAtUtc ?? cfg.PublishedAtUtc ?? cfg.CreatedAtUtc),
            new($"{origin}/admissions/portal/{college.Slug}", "weekly", "0.9", cfg.UpdatedAtUtc)
        };

        var pages = await dbContext.WebsitePages.IgnoreQueryFilters().AsNoTracking()
            .Where(p => !p.IsDeleted && p.TenantId == college.Id && p.Status == WebsitePublishStatus.Published)
            .OrderBy(p => p.DisplayOrder)
            .ToListAsync(cancellationToken);

        foreach (var p in pages)
        {
            list.Add(new SitemapUrlEntryDto(
                $"{prefix}/p/{p.Slug}",
                "weekly",
                "0.8",
                p.UpdatedAtUtc ?? p.PublishedAtUtc ?? p.CreatedAtUtc));
        }

        var articles = await dbContext.WebsiteContentItems.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == college.Id && c.Status == WebsitePublishStatus.Published)
            .OrderByDescending(c => c.PublishedAtUtc ?? c.CreatedAtUtc)
            .Take(200)
            .ToListAsync(cancellationToken);

        foreach (var a in articles)
        {
            list.Add(new SitemapUrlEntryDto(
                $"{prefix}?article={Uri.EscapeDataString(a.Slug)}",
                "weekly",
                "0.7",
                a.UpdatedAtUtc ?? a.PublishedAtUtc ?? a.CreatedAtUtc));
        }

        return list;
    }
}

internal sealed class WebsiteCmsService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    ITenantFileStorageService fileStorage,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IWebsiteCmsService
{
    private static readonly HashSet<string> AllowedPhotoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".gif"
    };

    private static readonly HashSet<string> AllowedDownloadExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".csv"
    };

    public async Task<WebsiteCmsOverviewDto> GetOverviewAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var (tenantId, college, cfg) = await EnsureSiteConfigAsync(collegeId, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var pages = await dbContext.WebsitePages.AsNoTracking().Where(p => p.TenantId == tenantId).Select(p => p.Status).ToListAsync(cancellationToken);
        var items = await dbContext.WebsiteContentItems.AsNoTracking().Where(c => c.TenantId == tenantId).Select(c => c.Status).ToListAsync(cancellationToken);
        var mediaCount = await dbContext.WebsiteMediaItems.AsNoTracking().CountAsync(m => m.TenantId == tenantId, cancellationToken);
        var downloadStats = await dbContext.WebsiteDownloadItems.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .Select(d => d.DownloadCount)
            .ToListAsync(cancellationToken);
        var openContacts = await dbContext.WebsiteContactSubmissions.AsNoTracking()
            .CountAsync(c => c.TenantId == tenantId && (c.Status == ContactInquiryStatus.New || c.Status == ContactInquiryStatus.InProgress), cancellationToken);

        return new WebsiteCmsOverviewDto(
            WebsiteCmsMapper.ToConfigDto(cfg, college),
            pages.Count,
            pages.Count(s => s == WebsitePublishStatus.Published),
            pages.Count(s => s == WebsitePublishStatus.InReview),
            items.Count,
            items.Count(s => s == WebsitePublishStatus.Published),
            items.Count(s => s == WebsitePublishStatus.InReview),
            mediaCount,
            downloadStats.Count,
            downloadStats.Sum(),
            openContacts);
    }

    public async Task<WebsiteSiteConfigDto> GetConfigAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var (_, college, cfg) = await EnsureSiteConfigAsync(collegeId, cancellationToken);
        return WebsiteCmsMapper.ToConfigDto(cfg, college);
    }

    public async Task<WebsiteSiteConfigDto> UpdateConfigAsync(UpdateWebsiteSiteConfigRequest request, CancellationToken cancellationToken = default)
    {
        var (tenantId, college, cfg) = await EnsureSiteConfigAsync(request.CollegeId, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        cfg.Update(
            request.SiteTitle,
            request.Tagline,
            request.HeroBadge,
            request.HeroHeadline,
            request.HeroSubheadline,
            request.HeroCtaText,
            request.HeroCtaUrl,
            request.SecondaryCtaText,
            request.SecondaryCtaUrl,
            request.HeroImageUrl,
            request.AboutSummary,
            request.VisionStatement,
            request.MissionStatement,
            request.PrincipalMessage,
            request.PrincipalName,
            request.PrimaryColor,
            request.SecondaryColor,
            request.AccentColor,
            request.FontFamily,
            request.ShowAdmissionsBanner,
            request.AdmissionsBannerText,
            request.FooterAboutText,
            request.ContactAddressOverride,
            request.ContactEmailOverride,
            request.ContactPhoneOverride,
            request.SocialLinksJson,
            request.SeoTitleTemplate,
            request.MetaDescription,
            request.MetaKeywords,
            request.OgImageUrl,
            request.CanonicalBaseUrl,
            request.RobotsIndex);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("website.config.updated", nameof(WebsiteSiteConfiguration), cfg.Id.ToString(),
            new { cfg.SiteTitle, cfg.PrimaryColor }, tenantId, cancellationToken: cancellationToken);

        return WebsiteCmsMapper.ToConfigDto(cfg, college);
    }

    public async Task<WebsiteSiteConfigDto> SetSitePublishedAsync(PublishSiteRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUserService.HasPermission(Permissions.Website.Publish))
        {
            throw new ForbiddenAccessException("Missing permission 'website.publish' to publish or unpublish the college website.");
        }

        var (tenantId, college, cfg) = await EnsureSiteConfigAsync(request.CollegeId, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var actor = currentUserService.Email ?? "admin";
        cfg.SetPublished(request.IsPublished, actor, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            request.IsPublished ? "website.site.published" : "website.site.unpublished",
            nameof(WebsiteSiteConfiguration), cfg.Id.ToString(),
            new { college.Slug, cfg.IsPublished }, tenantId, cancellationToken: cancellationToken);

        return WebsiteCmsMapper.ToConfigDto(cfg, college);
    }

    public async Task<IReadOnlyList<WebsiteNavigationItemDto>> GetNavigationAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var (tenantId, _, _) = await EnsureSiteConfigAsync(collegeId, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var items = await dbContext.WebsiteNavigationItems.AsNoTracking()
            .Where(n => n.TenantId == tenantId)
            .OrderBy(n => n.Location)
            .ThenBy(n => n.DisplayOrder)
            .ThenBy(n => n.Label)
            .ToListAsync(cancellationToken);

        return items.Select(WebsiteCmsMapper.ToNavDto).ToArray();
    }

    public async Task<WebsiteNavigationItemDto> CreateNavigationAsync(UpsertWebsiteNavigationRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = WebsiteNavigationItem.Create(
            tenantId, request.Location, request.Label, request.UrlOrSlug,
            request.IsExternal, request.OpenInNewTab, request.DisplayOrder, request.IsVisible, request.SectionGroup);

        dbContext.WebsiteNavigationItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToNavDto(item);
    }

    public async Task<WebsiteNavigationItemDto> UpdateNavigationAsync(Guid itemId, UpsertWebsiteNavigationRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteNavigationItems
            .FirstOrDefaultAsync(n => n.TenantId == tenantId && n.Id == itemId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteNavigationItem), itemId);

        item.Update(
            request.Location, request.Label, request.UrlOrSlug,
            request.IsExternal, request.OpenInNewTab, request.DisplayOrder, request.IsVisible, request.SectionGroup);

        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToNavDto(item);
    }

    public async Task DeleteNavigationAsync(Guid itemId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteNavigationItems
            .FirstOrDefaultAsync(n => n.TenantId == tenantId && n.Id == itemId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteNavigationItem), itemId);

        dbContext.WebsiteNavigationItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WebsitePageDto>> GetPagesAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var pages = await dbContext.WebsitePages.AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.Title)
            .ToListAsync(cancellationToken);

        return pages.Select(WebsiteCmsMapper.ToPageDto).ToArray();
    }

    public async Task<WebsitePageDto> CreatePageAsync(UpsertWebsitePageRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var normalizedSlug = WebsiteSlugHelper.Normalize(request.Slug);
        var exists = await dbContext.WebsitePages.AnyAsync(p => p.TenantId == tenantId && p.Slug == normalizedSlug, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"A website page with slug '{normalizedSlug}' already exists.");
        }

        var page = WebsitePage.Create(
            tenantId, normalizedSlug, request.Title, request.Summary, request.BodyMarkdown,
            request.HeroImageUrl, request.TemplateKey, request.DisplayOrder,
            request.MetaTitle, request.MetaDescription, request.MetaKeywords);

        dbContext.WebsitePages.Add(page);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToPageDto(page);
    }

    public async Task<WebsitePageDto> UpdatePageAsync(Guid pageId, UpsertWebsitePageRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var page = await dbContext.WebsitePages
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == pageId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsitePage), pageId);

        var normalizedSlug = WebsiteSlugHelper.Normalize(request.Slug);
        var conflict = await dbContext.WebsitePages
            .AnyAsync(p => p.TenantId == tenantId && p.Id != pageId && p.Slug == normalizedSlug, cancellationToken);
        if (conflict)
        {
            throw new ConflictException($"Another page already uses slug '{normalizedSlug}'.");
        }

        page.UpdateDetails(
            normalizedSlug, request.Title, request.Summary, request.BodyMarkdown,
            request.HeroImageUrl, request.TemplateKey, request.DisplayOrder,
            request.MetaTitle, request.MetaDescription, request.MetaKeywords);

        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToPageDto(page);
    }

    public async Task DeletePageAsync(Guid pageId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var page = await dbContext.WebsitePages
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == pageId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsitePage), pageId);

        dbContext.WebsitePages.Remove(page);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<WebsitePageDto> TransitionPageWorkflowAsync(
        Guid pageId,
        ContentWorkflowTransitionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var page = await dbContext.WebsitePages
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == pageId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsitePage), pageId);

        var actor = currentUserService.Email ?? "editor";
        var now = dateTimeProvider.UtcNow;
        ApplyWorkflowTransition(request.Action, request.Notes, actor, now,
            () => page.SubmitForReview(request.Notes),
            () => page.Publish(actor, now, request.Notes),
            () => page.RejectToDraft(actor, request.Notes),
            () => page.Archive(actor, now, request.Notes));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("website.page.workflow", nameof(WebsitePage), page.Id.ToString(),
            new { page.Slug, request.Action, Status = page.Status.ToString() }, tenantId, cancellationToken: cancellationToken);

        return WebsiteCmsMapper.ToPageDto(page);
    }

    public async Task<IReadOnlyList<WebsiteContentItemDto>> GetContentAsync(
        Guid? collegeId,
        WebsiteContentType? contentType,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.WebsiteContentItems.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (contentType.HasValue) query = query.Where(c => c.ContentType == contentType.Value);

        var list = await query
            .OrderByDescending(c => c.IsFeatured)
            .ThenByDescending(c => c.UpdatedAtUtc ?? c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return list.Select(WebsiteCmsMapper.ToContentDto).ToArray();
    }

    public async Task<WebsiteContentItemDto> CreateContentAsync(UpsertWebsiteContentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var normalizedSlug = WebsiteSlugHelper.Normalize(request.Slug);
        var exists = await dbContext.WebsiteContentItems.AnyAsync(c => c.TenantId == tenantId && c.Slug == normalizedSlug, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Content item with slug '{normalizedSlug}' already exists.");
        }

        var item = WebsiteContentItem.Create(
            tenantId, request.ContentType, normalizedSlug, request.Title, request.Summary,
            request.BodyMarkdown, request.CategoryTag, request.CoverImageUrl,
            request.EventStartUtc, request.EventEndUtc, request.EventLocation,
            request.IsFeatured, request.MetaTitle, request.MetaDescription);

        dbContext.WebsiteContentItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToContentDto(item);
    }

    public async Task<WebsiteContentItemDto> UpdateContentAsync(Guid itemId, UpsertWebsiteContentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteContentItems
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == itemId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteContentItem), itemId);

        var normalizedSlug = WebsiteSlugHelper.Normalize(request.Slug);
        var conflict = await dbContext.WebsiteContentItems
            .AnyAsync(c => c.TenantId == tenantId && c.Id != itemId && c.Slug == normalizedSlug, cancellationToken);
        if (conflict)
        {
            throw new ConflictException($"Another content item already uses slug '{normalizedSlug}'.");
        }

        item.UpdateDetails(
            request.ContentType, normalizedSlug, request.Title, request.Summary,
            request.BodyMarkdown, request.CategoryTag, request.CoverImageUrl,
            request.EventStartUtc, request.EventEndUtc, request.EventLocation,
            request.IsFeatured, request.MetaTitle, request.MetaDescription);

        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToContentDto(item);
    }

    public async Task DeleteContentAsync(Guid itemId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteContentItems
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == itemId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteContentItem), itemId);

        dbContext.WebsiteContentItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<WebsiteContentItemDto> TransitionContentWorkflowAsync(
        Guid itemId,
        ContentWorkflowTransitionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteContentItems
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == itemId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteContentItem), itemId);

        var actor = currentUserService.Email ?? "editor";
        var now = dateTimeProvider.UtcNow;
        ApplyWorkflowTransition(request.Action, request.Notes, actor, now,
            () => item.SubmitForReview(request.Notes),
            () => item.Publish(actor, now, request.Notes),
            () => item.RejectToDraft(actor, request.Notes),
            () => item.Archive(actor, now, request.Notes));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("website.content.workflow", nameof(WebsiteContentItem), item.Id.ToString(),
            new { item.Slug, request.Action, Status = item.Status.ToString() }, tenantId, cancellationToken: cancellationToken);

        return WebsiteCmsMapper.ToContentDto(item);
    }

    public async Task<IReadOnlyList<WebsiteMediaItemDto>> GetMediaAsync(
        Guid? collegeId,
        WebsiteMediaType? mediaType,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.WebsiteMediaItems.AsNoTracking().Where(m => m.TenantId == tenantId);
        if (mediaType.HasValue) query = query.Where(m => m.MediaType == mediaType.Value);

        var list = await query.OrderBy(m => m.DisplayOrder).ThenByDescending(m => m.CreatedAtUtc).ToListAsync(cancellationToken);
        return list.Select(WebsiteCmsMapper.ToMediaDto).ToArray();
    }

    public async Task<WebsiteMediaItemDto> CreateMediaAsync(UpsertWebsiteMediaRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = WebsiteMediaItem.Create(
            tenantId, request.MediaType, request.Title, request.Description, request.AlbumName,
            request.AltText, request.MediaUrl, request.ThumbnailUrl, null, null, null, 0,
            request.DisplayOrder, request.IsFeatured, request.IsPublished, dateTimeProvider.UtcNow);

        dbContext.WebsiteMediaItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToMediaDto(item);
    }

    public async Task<WebsiteMediaItemDto> UploadPhotoMediaAsync(
        Guid? collegeId,
        string title,
        string? description,
        string albumName,
        string altText,
        int displayOrder,
        bool isFeatured,
        bool isPublished,
        string originalFileName,
        string contentType,
        long contentLength,
        Stream contentStream,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (contentLength <= 0 || contentLength > 10 * 1024 * 1024)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Photo upload must be between 1 byte and 10 MB."]
            });
        }

        var ext = Path.GetExtension(originalFileName);
        if (!AllowedPhotoExtensions.Contains(ext))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Allowed photo formats: .png, .jpg, .jpeg, .webp, .gif."]
            });
        }

        var stored = await fileStorage.SaveAsync(tenantId, "website-media", originalFileName, contentType, contentStream, cancellationToken);
        var item = WebsiteMediaItem.Create(
            tenantId,
            WebsiteMediaType.Photo,
            title,
            description,
            albumName,
            altText,
            null,
            null,
            stored.StorageKey,
            stored.FileName,
            stored.ContentType,
            stored.SizeBytes,
            displayOrder,
            isFeatured,
            isPublished,
            dateTimeProvider.UtcNow);

        dbContext.WebsiteMediaItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToMediaDto(item);
    }

    public async Task<WebsiteMediaItemDto> UpdateMediaAsync(Guid mediaId, UpsertWebsiteMediaRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteMediaItems
            .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == mediaId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteMediaItem), mediaId);

        item.Update(
            request.MediaType, request.Title, request.Description, request.AlbumName,
            request.AltText, request.MediaUrl, request.ThumbnailUrl,
            request.DisplayOrder, request.IsFeatured, request.IsPublished, dateTimeProvider.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToMediaDto(item);
    }

    public async Task DeleteMediaAsync(Guid mediaId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteMediaItems
            .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == mediaId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteMediaItem), mediaId);

        dbContext.WebsiteMediaItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WebsiteDownloadItemDto>> GetDownloadsAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var list = await dbContext.WebsiteDownloadItems.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderBy(d => d.DisplayOrder)
            .ThenBy(d => d.Title)
            .ToListAsync(cancellationToken);

        return list.Select(WebsiteCmsMapper.ToDownloadDto).ToArray();
    }

    public async Task<WebsiteDownloadItemDto> CreateDownloadAsync(UpsertWebsiteDownloadRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (string.IsNullOrWhiteSpace(request.ExternalUrl))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["externalUrl"] = ["External URL is required when creating a linked download without file upload."]
            });
        }

        var item = WebsiteDownloadItem.Create(
            tenantId,
            request.Title,
            request.Category,
            request.Description,
            string.IsNullOrWhiteSpace(request.FileName) ? "document.pdf" : request.FileName,
            "application/pdf",
            0,
            null,
            request.ExternalUrl,
            request.DisplayOrder,
            request.IsPublished,
            dateTimeProvider.UtcNow);

        dbContext.WebsiteDownloadItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToDownloadDto(item);
    }

    public async Task<WebsiteDownloadItemDto> UploadDownloadFileAsync(
        Guid? collegeId,
        string title,
        string category,
        string? description,
        int displayOrder,
        bool isPublished,
        string originalFileName,
        string contentType,
        long contentLength,
        Stream contentStream,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (contentLength <= 0 || contentLength > 15 * 1024 * 1024)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Download file must be between 1 byte and 15 MB."]
            });
        }

        var ext = Path.GetExtension(originalFileName);
        if (!AllowedDownloadExtensions.Contains(ext))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Allowed document formats: .pdf, .doc, .docx, .xls, .xlsx, .ppt, .pptx, .txt, .csv."]
            });
        }

        var stored = await fileStorage.SaveAsync(tenantId, "website-downloads", originalFileName, contentType, contentStream, cancellationToken);
        var item = WebsiteDownloadItem.Create(
            tenantId,
            title,
            category,
            description,
            stored.FileName,
            stored.ContentType,
            stored.SizeBytes,
            stored.StorageKey,
            null,
            displayOrder,
            isPublished,
            dateTimeProvider.UtcNow);

        dbContext.WebsiteDownloadItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToDownloadDto(item);
    }

    public async Task<WebsiteDownloadItemDto> UpdateDownloadAsync(Guid downloadId, UpsertWebsiteDownloadRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteDownloadItems
            .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == downloadId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteDownloadItem), downloadId);

        item.Update(
            request.Title, request.Category, request.Description,
            request.ExternalUrl, request.DisplayOrder, request.IsPublished, dateTimeProvider.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToDownloadDto(item);
    }

    public async Task DeleteDownloadAsync(Guid downloadId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var item = await dbContext.WebsiteDownloadItems
            .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == downloadId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteDownloadItem), downloadId);

        dbContext.WebsiteDownloadItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WebsiteContactSubmissionDto>> GetContactSubmissionsAsync(
        Guid? collegeId,
        ContactInquiryStatus? status,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.WebsiteContactSubmissions.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);

        var list = await query.OrderByDescending(c => c.CreatedAtUtc).Take(250).ToListAsync(cancellationToken);
        return list.Select(WebsiteCmsMapper.ToContactDto).ToArray();
    }

    public async Task<WebsiteContactSubmissionDto> UpdateContactSubmissionAsync(
        Guid submissionId,
        UpdateContactSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var submission = await dbContext.WebsiteContactSubmissions
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == submissionId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteContactSubmission), submissionId);

        submission.UpdateTriage(request.Status, request.AssignedToEmail, request.ResponseNotes, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return WebsiteCmsMapper.ToContactDto(submission);
    }

    public async Task<WebsiteSitemapPreviewDto> GetSitemapPreviewAsync(Guid? collegeId, string baseUrl, CancellationToken cancellationToken = default)
    {
        var (_, college, cfg) = await EnsureSiteConfigAsync(collegeId, cancellationToken);
        var entries = await WebsiteCmsMapper.BuildSitemapEntriesAsync(dbContext, college, cfg, baseUrl, cancellationToken);
        return new WebsiteSitemapPreviewDto(
            college.Slug,
            $"/api/v1/public/website/{college.Slug}/sitemap.xml",
            cfg.RobotsIndex,
            entries);
    }

    private void ApplyWorkflowTransition(
        string action,
        string? notes,
        string actor,
        DateTimeOffset now,
        Action onSubmitForReview,
        Action onPublish,
        Action onRejectToDraft,
        Action onArchive)
    {
        switch (action.Trim().ToUpperInvariant())
        {
            case "SUBMITFORREVIEW":
                onSubmitForReview();
                break;
            case "PUBLISH":
                if (!currentUserService.HasPermission(Permissions.Website.Publish))
                {
                    throw new ForbiddenAccessException("Missing permission 'website.publish' to publish website content.");
                }
                onPublish();
                break;
            case "REJECTTODRAFT":
                if (!currentUserService.HasPermission(Permissions.Website.Publish))
                {
                    throw new ForbiddenAccessException("Missing permission 'website.publish' to return content to draft.");
                }
                onRejectToDraft();
                break;
            case "ARCHIVE":
                if (!currentUserService.HasPermission(Permissions.Website.Publish))
                {
                    throw new ForbiddenAccessException("Missing permission 'website.publish' to archive published content.");
                }
                onArchive();
                break;
            default:
                throw new ValidationException(new Dictionary<string, string[]>
                {
                    ["action"] = [$"Unsupported workflow action '{action}'."]
                });
        }
    }

    private async Task<(Guid TenantId, College College, WebsiteSiteConfiguration Config)> EnsureSiteConfigAsync(
        Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == tenantId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException(nameof(College), tenantId);

        var cfg = await dbContext.WebsiteSiteConfigurations
            .FirstOrDefaultAsync(c => c.TenantId == tenantId, cancellationToken);

        if (cfg is not null)
        {
            return (tenantId, college, cfg);
        }

        cfg = WebsiteSiteConfiguration.CreateDefault(
            tenantId,
            college.Name,
            college.Slug,
            college.PrimaryColor,
            college.SecondaryColor,
            college.AccentColor);
        dbContext.WebsiteSiteConfigurations.Add(cfg);

        var hasNav = await dbContext.WebsiteNavigationItems.AnyAsync(n => n.TenantId == tenantId, cancellationToken);
        if (!hasNav)
        {
            dbContext.WebsiteNavigationItems.AddRange(
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Header, "About", "#about", false, false, 1, true, "Primary"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Header, "Departments", "#departments", false, false, 2, true, "Primary"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Header, "Courses", "#courses", false, false, 3, true, "Primary"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Header, "Faculty", "#faculty", false, false, 4, true, "Primary"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Header, "Admissions", "#admissions", false, false, 5, true, "Primary"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Header, "Placements", "#placements", false, false, 6, true, "Primary"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Header, "Contact", "#contact", false, false, 7, true, "Primary"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Footer, "Admission Portal", $"/admissions/portal/{college.Slug}", false, false, 1, true, "Admissions"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Footer, "Track Application", "/admissions/track", false, false, 2, true, "Admissions"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Footer, "Verify Certificate", "/verify-certificate", false, false, 3, true, "Resources"),
                WebsiteNavigationItem.Create(tenantId, WebsiteNavLocation.Footer, "Download Center", "#downloads", false, false, 4, true, "Resources"));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (tenantId, college, cfg);
    }
}
