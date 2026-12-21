using System.Xml.Linq;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Website.Abstractions;
using CollegeERP.Application.Website.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Placement;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Domain.Website;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Website.Services;

internal sealed class PublicWebsiteService(
    CollegeErpDbContext dbContext,
    ITenantExecutionScope tenantExecutionScope,
    ITenantFileStorageService fileStorage,
    IDateTimeProvider dateTimeProvider) : IPublicWebsiteService
{
    public async Task<IReadOnlyList<PublicWebsiteDirectoryItemDto>> GetDirectoryAsync(CancellationToken cancellationToken = default)
    {
        var activeColleges = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.Status == CollegeStatus.Active)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var publishedConfigs = await dbContext.WebsiteSiteConfigurations.IgnoreQueryFilters().AsNoTracking()
            .Where(cfg => !cfg.IsDeleted && cfg.IsPublished)
            .ToListAsync(cancellationToken);

        var configByTenant = publishedConfigs.ToDictionary(c => c.TenantId);
        var openCyclesByTenant = (await dbContext.AdmissionCycles.IgnoreQueryFilters().AsNoTracking()
            .Where(a => !a.IsDeleted && a.IsPublished && a.IsActive)
            .GroupBy(a => a.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken)).ToDictionary(x => x.TenantId, x => x.Count);

        var deptCountByTenant = (await dbContext.Departments.IgnoreQueryFilters().AsNoTracking()
            .Where(d => !d.IsDeleted && d.IsActive)
            .GroupBy(d => d.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken)).ToDictionary(x => x.TenantId, x => x.Count);

        var courseCountByTenant = (await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.IsActive)
            .GroupBy(c => c.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken)).ToDictionary(x => x.TenantId, x => x.Count);

        return activeColleges
            .Where(c => configByTenant.ContainsKey(c.Id))
            .Select(c =>
            {
                var cfg = configByTenant[c.Id];
                return new PublicWebsiteDirectoryItemDto(
                    c.Id,
                    c.Slug,
                    cfg.SiteTitle,
                    c.ShortName,
                    cfg.Tagline,
                    c.City,
                    c.State,
                    c.Country,
                    c.AccreditationGrade,
                    c.EstablishedYear,
                    cfg.PrimaryColor,
                    cfg.SecondaryColor,
                    !string.IsNullOrWhiteSpace(c.LogoStorageKey),
                    openCyclesByTenant.GetValueOrDefault(c.Id),
                    deptCountByTenant.GetValueOrDefault(c.Id),
                    courseCountByTenant.GetValueOrDefault(c.Id));
            })
            .ToArray();
    }

    public async Task<PublicCollegeWebsiteDto> GetCollegeWebsiteAsync(string slug, CancellationToken cancellationToken = default)
    {
        var (college, cfg) = await ResolvePublishedSiteAsync(slug, cancellationToken);
        var tenantId = college.Id;
        var now = dateTimeProvider.UtcNow;

        var navItems = await dbContext.WebsiteNavigationItems.IgnoreQueryFilters().AsNoTracking()
            .Where(n => !n.IsDeleted && n.TenantId == tenantId && n.IsVisible)
            .OrderBy(n => n.DisplayOrder)
            .ThenBy(n => n.Label)
            .ToListAsync(cancellationToken);

        var departments = await dbContext.Departments.IgnoreQueryFilters().AsNoTracking()
            .Where(d => !d.IsDeleted && d.TenantId == tenantId && d.IsActive)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        var programs = await dbContext.AcademicPrograms.IgnoreQueryFilters().AsNoTracking()
            .Where(p => !p.IsDeleted && p.TenantId == tenantId && p.IsActive)
            .ToListAsync(cancellationToken);
        var programById = programs.ToDictionary(p => p.Id);
        var deptById = departments.ToDictionary(d => d.Id);

        var courses = await dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == tenantId && c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var faculty = await dbContext.FacultyMembers.IgnoreQueryFilters().AsNoTracking()
            .Where(f => !f.IsDeleted && f.TenantId == tenantId && (f.Status == FacultyStatus.Active || f.OnboardingCompleted))
            .OrderBy(f => f.FirstName)
            .ThenBy(f => f.LastName)
            .ToListAsync(cancellationToken);

        var admissionCycles = await dbContext.AdmissionCycles.IgnoreQueryFilters().AsNoTracking()
            .Where(cy => !cy.IsDeleted && cy.TenantId == tenantId && cy.IsPublished && cy.IsActive)
            .OrderBy(cy => cy.EndDate)
            .ToListAsync(cancellationToken);

        var pages = await dbContext.WebsitePages.IgnoreQueryFilters().AsNoTracking()
            .Where(p => !p.IsDeleted && p.TenantId == tenantId && p.Status == WebsitePublishStatus.Published)
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.Title)
            .ToListAsync(cancellationToken);

        var contentItems = await dbContext.WebsiteContentItems.IgnoreQueryFilters().AsNoTracking()
            .Where(i => !i.IsDeleted && i.TenantId == tenantId && i.Status == WebsitePublishStatus.Published)
            .OrderByDescending(i => i.IsFeatured)
            .ThenByDescending(i => i.PublishedAtUtc ?? i.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var notices = await dbContext.CollegeNotices.IgnoreQueryFilters().AsNoTracking()
            .Where(n => !n.IsDeleted && n.TenantId == tenantId && n.IsPublished
                        && (n.TargetAudience == NoticeAudience.All || n.TargetAudience == NoticeAudience.Students)
                        && (!n.ExpiresAtUtc.HasValue || n.ExpiresAtUtc.Value >= now))
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.PublishedAtUtc ?? n.CreatedAtUtc)
            .Take(12)
            .ToListAsync(cancellationToken);

        var mediaItems = await dbContext.WebsiteMediaItems.IgnoreQueryFilters().AsNoTracking()
            .Where(m => !m.IsDeleted && m.TenantId == tenantId && m.IsPublished)
            .OrderByDescending(m => m.IsFeatured)
            .ThenBy(m => m.DisplayOrder)
            .ThenByDescending(m => m.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var downloads = await dbContext.WebsiteDownloadItems.IgnoreQueryFilters().AsNoTracking()
            .Where(d => !d.IsDeleted && d.TenantId == tenantId && d.IsPublished)
            .OrderBy(d => d.DisplayOrder)
            .ThenBy(d => d.Title)
            .ToListAsync(cancellationToken);

        var placementCompanies = await dbContext.PlacementCompanies.IgnoreQueryFilters().AsNoTracking()
            .Where(pc => !pc.IsDeleted && pc.TenantId == tenantId && pc.Status == CompanyStatus.Approved)
            .OrderBy(pc => pc.Tier)
            .ThenBy(pc => pc.Name)
            .ToListAsync(cancellationToken);

        var activeDrivesCount = await dbContext.PlacementDrives.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(pd => !pd.IsDeleted && pd.TenantId == tenantId && pd.Status == PlacementDriveStatus.Open, cancellationToken);

        var offers = await dbContext.PlacementOfferLetters.IgnoreQueryFilters().AsNoTracking()
            .Where(o => !o.IsDeleted && o.TenantId == tenantId)
            .Select(o => new { o.AnnualPackageCtc, o.CurrencyCode })
            .ToListAsync(cancellationToken);

        var alumni = await dbContext.AlumniPlacementRecords.IgnoreQueryFilters().AsNoTracking()
            .Where(a => !a.IsDeleted && a.TenantId == tenantId)
            .OrderByDescending(a => a.AnnualPackage ?? 0m)
            .Take(8)
            .ToListAsync(cancellationToken);

        var courseCountsByDept = courses
            .Where(c => programById.ContainsKey(c.ProgramId))
            .GroupBy(c => programById[c.ProgramId].DepartmentId)
            .ToDictionary(g => g.Key, g => g.Count());

        var facultyCountsByDept = faculty
            .Where(f => f.PrimaryDepartmentId.HasValue)
            .GroupBy(f => f.PrimaryDepartmentId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var fullAddress = cfg.ContactAddressOverride ?? string.Join(
            ", ",
            new[] { college.AddressLine1, college.AddressLine2, college.City, college.State, college.Country, college.PostalCode }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

        var collegeDto = new PublicCollegeBrandDto(
            college.Id,
            college.Slug,
            college.Name,
            college.ShortName,
            college.AffiliationNumber,
            college.AccreditationGrade,
            college.EstablishedYear,
            string.IsNullOrWhiteSpace(fullAddress) ? null : fullAddress,
            college.City,
            college.State,
            college.Country,
            college.PostalCode,
            cfg.ContactEmailOverride ?? college.PrimaryEmail,
            college.SupportEmail,
            cfg.ContactPhoneOverride ?? college.PhoneNumber,
            !string.IsNullOrWhiteSpace(college.LogoStorageKey),
            college.CurrentAcademicYear);

        var announcements = contentItems
            .Where(c => c.ContentType == WebsiteContentType.Announcement)
            .Select(c => new PublicAnnouncementDto(
                c.Id.ToString(),
                c.Title,
                c.Summary,
                c.CategoryTag ?? "Website Announcement",
                c.IsFeatured ? "High" : "Normal",
                c.IsFeatured,
                c.PublishedAtUtc ?? c.CreatedAtUtc,
                c.Slug))
            .Concat(notices.Select(n => new PublicAnnouncementDto(
                $"notice-{n.Id}",
                n.Title,
                n.Content.Length > 260 ? n.Content[..257] + "..." : n.Content,
                n.Category.ToString(),
                n.Priority.ToString(),
                n.IsPinned,
                n.PublishedAtUtc ?? n.CreatedAtUtc,
                null)))
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAtUtc)
            .Take(20)
            .ToArray();

        var highestPkg = offers.Count > 0 ? offers.Max(o => o.AnnualPackageCtc) : (alumni.Count > 0 ? alumni.Max(a => a.AnnualPackage ?? 0m) : 0m);
        var avgPkg = offers.Count > 0
            ? Math.Round(offers.Average(o => o.AnnualPackageCtc), 2)
            : (alumni.Any(a => a.AnnualPackage.HasValue) ? Math.Round(alumni.Where(a => a.AnnualPackage.HasValue).Average(a => a.AnnualPackage!.Value), 2) : 0m);

        var placementHighlights = new PublicPlacementHighlightsDto(
            placementCompanies.Count,
            activeDrivesCount,
            offers.Count,
            highestPkg,
            avgPkg,
            offers.FirstOrDefault()?.CurrencyCode ?? college.CurrencyCode,
            placementCompanies.Take(12).Select(pc => new PublicPlacementCompanyDto(
                pc.Name, pc.Industry, pc.Tier.ToString(), pc.HeadquartersCity, pc.WebsiteUrl)).ToArray(),
            alumni.Select(a => new PublicAlumniHighlightDto(
                a.GraduationYear, a.CompanyName, a.JobTitle, a.Location, a.AnnualPackage, a.CurrencyCode)).ToArray());

        var seoTitle = cfg.SeoTitleTemplate.Replace("{page}", "Home", StringComparison.OrdinalIgnoreCase)
            .Replace("{site}", cfg.SiteTitle, StringComparison.OrdinalIgnoreCase);

        return new PublicCollegeWebsiteDto(
            collegeDto,
            WebsiteCmsMapper.ToConfigDto(cfg, college),
            navItems.Where(n => n.Location == WebsiteNavLocation.Header).Select(WebsiteCmsMapper.ToNavDto).ToArray(),
            navItems.Where(n => n.Location == WebsiteNavLocation.Footer).Select(WebsiteCmsMapper.ToNavDto).ToArray(),
            departments.Select(d => new PublicDepartmentDto(
                d.Id, d.Code, d.Name, d.ShortName, d.HeadOfDepartmentName, d.Email, d.Description,
                courseCountsByDept.GetValueOrDefault(d.Id), facultyCountsByDept.GetValueOrDefault(d.Id))).ToArray(),
            courses.Select(c =>
            {
                programById.TryGetValue(c.ProgramId, out var prog);
                var deptName = prog is not null && deptById.TryGetValue(prog.DepartmentId, out var dept) ? dept.Name : "General";
                return new PublicCourseDto(
                    c.Id, c.Code, c.Name, c.Description, prog?.Name ?? "Academic Program",
                    prog?.DegreeLevel.ToString() ?? "Degree", deptName,
                    prog?.DurationYears ?? 4, prog?.TotalSemesters ?? 8, c.DeliveryMode.ToString(), c.IntakeCapacity);
            }).ToArray(),
            faculty.Select(f =>
            {
                var deptName = f.PrimaryDepartmentId.HasValue && deptById.TryGetValue(f.PrimaryDepartmentId.Value, out var d) ? d.Name : null;
                return new PublicFacultyDto(
                    f.Id,
                    string.Join(" ", new[] { f.FirstName, f.MiddleName, f.LastName }.Where(x => !string.IsNullOrWhiteSpace(x))),
                    f.Designation.ToString(),
                    f.Specialization,
                    deptName,
                    f.OfficeLocation,
                    f.Email,
                    f.PhotoUrl);
            }).ToArray(),
            admissionCycles.Select(a => new PublicAdmissionCycleDto(
                a.Id, a.Code, a.Title, a.AnnouncementSummary, a.StartDate, a.EndDate,
                a.ApplicationFeeAmount, a.CurrencyCode, a.DefaultMinimumPercentage, a.RequiresEntranceExam,
                $"/admissions/portal/{college.Slug}")).ToArray(),
            pages.Select(WebsiteCmsMapper.ToPageDto).ToArray(),
            contentItems.Where(i => i.ContentType == WebsiteContentType.News).Select(WebsiteCmsMapper.ToContentDto).ToArray(),
            contentItems.Where(i => i.ContentType == WebsiteContentType.Event).Select(WebsiteCmsMapper.ToContentDto).ToArray(),
            announcements,
            mediaItems.Where(m => m.MediaType == WebsiteMediaType.Photo).Select(WebsiteCmsMapper.ToMediaDto).ToArray(),
            mediaItems.Where(m => m.MediaType == WebsiteMediaType.Video).Select(WebsiteCmsMapper.ToMediaDto).ToArray(),
            placementHighlights,
            downloads.Select(WebsiteCmsMapper.ToDownloadDto).ToArray(),
            new PublicSeoDto(
                seoTitle,
                cfg.MetaDescription,
                cfg.MetaKeywords,
                cfg.OgImageUrl ?? cfg.HeroImageUrl,
                cfg.CanonicalBaseUrl,
                cfg.RobotsIndex,
                $"/api/v1/public/website/{college.Slug}/sitemap.xml"));
    }

    public async Task<WebsitePageDto> GetPublishedPageAsync(string slug, string pageSlug, CancellationToken cancellationToken = default)
    {
        var (college, _) = await ResolvePublishedSiteAsync(slug, cancellationToken);
        var normalizedPageSlug = WebsiteSlugHelper.Normalize(pageSlug);

        var page = await dbContext.WebsitePages.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(
                p => !p.IsDeleted && p.TenantId == college.Id && p.Slug == normalizedPageSlug && p.Status == WebsitePublishStatus.Published,
                cancellationToken)
            ?? throw new NotFoundException(nameof(WebsitePage), normalizedPageSlug);

        return WebsiteCmsMapper.ToPageDto(page);
    }

    public async Task<WebsiteContentItemDto> GetPublishedContentAsync(string slug, string contentSlug, CancellationToken cancellationToken = default)
    {
        var (college, _) = await ResolvePublishedSiteAsync(slug, cancellationToken);
        var normalizedSlug = WebsiteSlugHelper.Normalize(contentSlug);

        var item = await dbContext.WebsiteContentItems.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(
                c => !c.IsDeleted && c.TenantId == college.Id && c.Slug == normalizedSlug && c.Status == WebsitePublishStatus.Published,
                cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteContentItem), normalizedSlug);

        return WebsiteCmsMapper.ToContentDto(item);
    }

    public async Task<WebsiteBinaryFileDto> GetCollegeLogoAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Status == CollegeStatus.Active && c.Slug == normalizedSlug, cancellationToken)
            ?? throw new NotFoundException(nameof(College), normalizedSlug);

        if (string.IsNullOrWhiteSpace(college.LogoStorageKey))
        {
            throw new NotFoundException("CollegeLogo", normalizedSlug);
        }

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id);
        var file = await fileStorage.OpenReadAsync(college.Id, college.LogoStorageKey, cancellationToken);
        await using var ms = new MemoryStream();
        await using var stream = file.Content;
        await stream.CopyToAsync(ms, cancellationToken);
        return new WebsiteBinaryFileDto(ms.ToArray(), college.LogoContentType ?? file.ContentType, college.LogoFileName ?? "logo");
    }

    public async Task<WebsiteBinaryFileDto> GetPublishedMediaFileAsync(string slug, Guid mediaId, CancellationToken cancellationToken = default)
    {
        var (college, _) = await ResolvePublishedSiteAsync(slug, cancellationToken);
        var item = await dbContext.WebsiteMediaItems.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(
                m => !m.IsDeleted && m.TenantId == college.Id && m.Id == mediaId && m.IsPublished,
                cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteMediaItem), mediaId);

        if (string.IsNullOrWhiteSpace(item.StorageKey))
        {
            throw new NotFoundException("WebsiteMediaFile", mediaId);
        }

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id);
        var stored = await fileStorage.OpenReadAsync(college.Id, item.StorageKey, cancellationToken);
        await using var ms = new MemoryStream();
        await using var stream = stored.Content;
        await stream.CopyToAsync(ms, cancellationToken);
        return new WebsiteBinaryFileDto(ms.ToArray(), item.ContentType ?? stored.ContentType, item.FileName ?? "media");
    }

    public async Task<WebsiteBinaryFileDto> DownloadPublishedResourceAsync(string slug, Guid downloadId, CancellationToken cancellationToken = default)
    {
        var (college, _) = await ResolvePublishedSiteAsync(slug, cancellationToken);
        using var _ = tenantExecutionScope.BeginTenantScope(college.Id);

        var item = await dbContext.WebsiteDownloadItems.IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                d => !d.IsDeleted && d.TenantId == college.Id && d.Id == downloadId && d.IsPublished,
                cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteDownloadItem), downloadId);

        if (string.IsNullOrWhiteSpace(item.StorageKey))
        {
            throw new NotFoundException("WebsiteDownloadFile", downloadId);
        }

        item.IncrementDownloadCount();
        await dbContext.SaveChangesAsync(cancellationToken);

        var stored = await fileStorage.OpenReadAsync(college.Id, item.StorageKey, cancellationToken);
        await using var ms = new MemoryStream();
        await using var stream = stored.Content;
        await stream.CopyToAsync(ms, cancellationToken);
        return new WebsiteBinaryFileDto(ms.ToArray(), item.ContentType, item.FileName);
    }

    public async Task<WebsiteContactSubmissionDto> SubmitContactFormAsync(
        string slug,
        SubmitContactFormRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var (college, _) = await ResolvePublishedSiteAsync(slug, cancellationToken);
        using var _ = tenantExecutionScope.BeginTenantScope(college.Id);

        var submission = WebsiteContactSubmission.Create(
            college.Id,
            request.FullName,
            request.Email,
            request.PhoneNumber,
            request.Subject,
            request.DepartmentInterest,
            request.Message,
            ipAddress);

        dbContext.WebsiteContactSubmissions.Add(submission);
        await dbContext.SaveChangesAsync(cancellationToken);

        return WebsiteCmsMapper.ToContactDto(submission);
    }

    public async Task<string> BuildSitemapXmlAsync(string slug, string baseUrl, CancellationToken cancellationToken = default)
    {
        var (college, cfg) = await ResolvePublishedSiteAsync(slug, cancellationToken);
        var entries = await WebsiteCmsMapper.BuildSitemapEntriesAsync(dbContext, college, cfg, baseUrl, cancellationToken);

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(ns + "urlset",
                entries.Select(e =>
                {
                    var el = new XElement(ns + "url",
                        new XElement(ns + "loc", e.Loc),
                        new XElement(ns + "changefreq", e.ChangeFreq),
                        new XElement(ns + "priority", e.Priority));
                    if (e.LastModifiedUtc.HasValue)
                    {
                        el.Add(new XElement(ns + "lastmod", e.LastModifiedUtc.Value.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ")));
                    }
                    return el;
                })));

        return doc.Declaration + Environment.NewLine + doc.ToString(SaveOptions.DisableFormatting);
    }

    private async Task<(College College, WebsiteSiteConfiguration Config)> ResolvePublishedSiteAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var normalized = WebsiteSlugHelper.Normalize(slug);
        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Status == CollegeStatus.Active && c.Slug == normalized, cancellationToken)
            ?? throw new NotFoundException(nameof(College), normalized);

        var cfg = await dbContext.WebsiteSiteConfigurations.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(x => !x.IsDeleted && x.TenantId == college.Id && x.IsPublished, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteSiteConfiguration), college.Slug);

        return (college, cfg);
    }
}
