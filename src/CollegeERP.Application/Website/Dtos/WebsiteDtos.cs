using CollegeERP.Domain.Website;

namespace CollegeERP.Application.Website.Dtos;

public sealed record WebsiteSiteConfigDto(
    Guid Id,
    Guid CollegeId,
    string CollegeSlug,
    string CollegeName,
    bool IsPublished,
    string SiteTitle,
    string Tagline,
    string HeroBadge,
    string HeroHeadline,
    string HeroSubheadline,
    string HeroCtaText,
    string HeroCtaUrl,
    string SecondaryCtaText,
    string SecondaryCtaUrl,
    string? HeroImageUrl,
    string AboutSummary,
    string VisionStatement,
    string MissionStatement,
    string? PrincipalMessage,
    string? PrincipalName,
    string PrimaryColor,
    string SecondaryColor,
    string AccentColor,
    string FontFamily,
    bool ShowAdmissionsBanner,
    string? AdmissionsBannerText,
    string? FooterAboutText,
    string? ContactAddressOverride,
    string? ContactEmailOverride,
    string? ContactPhoneOverride,
    string SocialLinksJson,
    string SeoTitleTemplate,
    string MetaDescription,
    string MetaKeywords,
    string? OgImageUrl,
    string? CanonicalBaseUrl,
    bool RobotsIndex,
    DateTimeOffset? PublishedAtUtc,
    string? PublishedBy,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpdateWebsiteSiteConfigRequest(
    Guid? CollegeId,
    string SiteTitle,
    string Tagline,
    string HeroBadge,
    string HeroHeadline,
    string HeroSubheadline,
    string HeroCtaText,
    string HeroCtaUrl,
    string SecondaryCtaText,
    string SecondaryCtaUrl,
    string? HeroImageUrl,
    string AboutSummary,
    string VisionStatement,
    string MissionStatement,
    string? PrincipalMessage,
    string? PrincipalName,
    string PrimaryColor,
    string SecondaryColor,
    string AccentColor,
    string FontFamily,
    bool ShowAdmissionsBanner,
    string? AdmissionsBannerText,
    string? FooterAboutText,
    string? ContactAddressOverride,
    string? ContactEmailOverride,
    string? ContactPhoneOverride,
    string SocialLinksJson,
    string SeoTitleTemplate,
    string MetaDescription,
    string MetaKeywords,
    string? OgImageUrl,
    string? CanonicalBaseUrl,
    bool RobotsIndex);

public sealed record PublishSiteRequest(
    Guid? CollegeId,
    bool IsPublished);

public sealed record WebsiteNavigationItemDto(
    Guid Id,
    WebsiteNavLocation Location,
    string Label,
    string UrlOrSlug,
    bool IsExternal,
    bool OpenInNewTab,
    int DisplayOrder,
    bool IsVisible,
    string? SectionGroup);

public sealed record UpsertWebsiteNavigationRequest(
    Guid? CollegeId,
    WebsiteNavLocation Location,
    string Label,
    string UrlOrSlug,
    bool IsExternal,
    bool OpenInNewTab,
    int DisplayOrder,
    bool IsVisible,
    string? SectionGroup);

public sealed record WebsitePageDto(
    Guid Id,
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    string? HeroImageUrl,
    string TemplateKey,
    int DisplayOrder,
    WebsitePublishStatus Status,
    string? MetaTitle,
    string? MetaDescription,
    string? MetaKeywords,
    DateTimeOffset? PublishedAtUtc,
    string? PublishedBy,
    string? ReviewedBy,
    string? ReviewNotes,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpsertWebsitePageRequest(
    Guid? CollegeId,
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    string? HeroImageUrl,
    string TemplateKey,
    int DisplayOrder,
    string? MetaTitle,
    string? MetaDescription,
    string? MetaKeywords);

public sealed record WebsiteContentItemDto(
    Guid Id,
    WebsiteContentType ContentType,
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    string? CategoryTag,
    string? CoverImageUrl,
    DateTimeOffset? EventStartUtc,
    DateTimeOffset? EventEndUtc,
    string? EventLocation,
    bool IsFeatured,
    WebsitePublishStatus Status,
    string? MetaTitle,
    string? MetaDescription,
    DateTimeOffset? PublishedAtUtc,
    string? PublishedBy,
    string? ReviewedBy,
    string? ReviewNotes,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpsertWebsiteContentRequest(
    Guid? CollegeId,
    WebsiteContentType ContentType,
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    string? CategoryTag,
    string? CoverImageUrl,
    DateTimeOffset? EventStartUtc,
    DateTimeOffset? EventEndUtc,
    string? EventLocation,
    bool IsFeatured,
    string? MetaTitle,
    string? MetaDescription);

public sealed record ContentWorkflowTransitionRequest(
    Guid? CollegeId,
    string Action,
    string? Notes);

public sealed record WebsiteMediaItemDto(
    Guid Id,
    WebsiteMediaType MediaType,
    string Title,
    string? Description,
    string AlbumName,
    string AltText,
    string? MediaUrl,
    string? ThumbnailUrl,
    bool HasStoredFile,
    string? FileName,
    string? ContentType,
    long FileSizeBytes,
    int DisplayOrder,
    bool IsFeatured,
    bool IsPublished,
    DateTimeOffset? PublishedAtUtc);

public sealed record UpsertWebsiteMediaRequest(
    Guid? CollegeId,
    WebsiteMediaType MediaType,
    string Title,
    string? Description,
    string AlbumName,
    string AltText,
    string? MediaUrl,
    string? ThumbnailUrl,
    int DisplayOrder,
    bool IsFeatured,
    bool IsPublished);

public sealed record WebsiteDownloadItemDto(
    Guid Id,
    string Title,
    string Category,
    string? Description,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    bool HasStoredFile,
    string? ExternalUrl,
    int DisplayOrder,
    bool IsPublished,
    int DownloadCount,
    DateTimeOffset? PublishedAtUtc);

public sealed record UpsertWebsiteDownloadRequest(
    Guid? CollegeId,
    string Title,
    string Category,
    string? Description,
    string? FileName,
    string? ExternalUrl,
    int DisplayOrder,
    bool IsPublished);

public sealed record WebsiteContactSubmissionDto(
    Guid Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Subject,
    string? DepartmentInterest,
    string Message,
    ContactInquiryStatus Status,
    string? AssignedToEmail,
    string? ResponseNotes,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ResolvedAtUtc);

public sealed record UpdateContactSubmissionRequest(
    Guid? CollegeId,
    ContactInquiryStatus Status,
    string? AssignedToEmail,
    string? ResponseNotes);

public sealed record SitemapUrlEntryDto(
    string Loc,
    string ChangeFreq,
    string Priority,
    DateTimeOffset? LastModifiedUtc);

public sealed record WebsiteSitemapPreviewDto(
    string CollegeSlug,
    string SitemapEndpoint,
    bool RobotsIndex,
    IReadOnlyList<SitemapUrlEntryDto> Entries);

public sealed record WebsiteCmsOverviewDto(
    WebsiteSiteConfigDto Config,
    int TotalPages,
    int PublishedPages,
    int PendingReviewPages,
    int TotalContentItems,
    int PublishedContentItems,
    int PendingReviewContentItems,
    int TotalMediaItems,
    int TotalDownloadItems,
    int TotalDownloadHits,
    int OpenContactInquiries);

public sealed record WebsiteBinaryFileDto(
    byte[] ContentBytes,
    string ContentType,
    string FileName);

// Public Website Contracts
public sealed record PublicWebsiteDirectoryItemDto(
    Guid CollegeId,
    string Slug,
    string Name,
    string? ShortName,
    string Tagline,
    string? City,
    string? State,
    string? Country,
    string? AccreditationGrade,
    int? EstablishedYear,
    string PrimaryColor,
    string SecondaryColor,
    bool HasLogo,
    int OpenAdmissionCyclesCount,
    int DepartmentCount,
    int CourseCount);

public sealed record PublicCollegeBrandDto(
    Guid CollegeId,
    string Slug,
    string Name,
    string? ShortName,
    string? AffiliationNumber,
    string? AccreditationGrade,
    int? EstablishedYear,
    string? Address,
    string? City,
    string? State,
    string? Country,
    string? PostalCode,
    string? Email,
    string? SupportEmail,
    string? PhoneNumber,
    bool HasLogo,
    string CurrentAcademicYear);

public sealed record PublicDepartmentDto(
    Guid Id,
    string Code,
    string Name,
    string? ShortName,
    string? HeadOfDepartmentName,
    string? Email,
    string? Description,
    int CourseCount,
    int FacultyCount);

public sealed record PublicCourseDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string ProgramName,
    string DegreeLevel,
    string DepartmentName,
    int DurationYears,
    int TotalSemesters,
    string DeliveryMode,
    int IntakeCapacity);

public sealed record PublicFacultyDto(
    Guid Id,
    string FullName,
    string Designation,
    string? Specialization,
    string? DepartmentName,
    string? OfficeLocation,
    string Email,
    string? PhotoUrl);

public sealed record PublicAdmissionCycleDto(
    Guid Id,
    string Code,
    string Title,
    string AnnouncementSummary,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ApplicationFeeAmount,
    string CurrencyCode,
    decimal DefaultMinimumPercentage,
    bool RequiresEntranceExam,
    string ApplyUrl);

public sealed record PublicAnnouncementDto(
    string Id,
    string Title,
    string Summary,
    string Category,
    string Priority,
    bool IsPinned,
    DateTimeOffset? PublishedAtUtc,
    string? Slug);

public sealed record PublicPlacementCompanyDto(
    string Name,
    string Industry,
    string Tier,
    string? HeadquartersCity,
    string? WebsiteUrl);

public sealed record PublicAlumniHighlightDto(
    int GraduationYear,
    string CompanyName,
    string JobTitle,
    string? Location,
    decimal? AnnualPackage,
    string CurrencyCode);

public sealed record PublicPlacementHighlightsDto(
    int ApprovedCompaniesCount,
    int ActiveDrivesCount,
    int TotalOffersIssued,
    decimal HighestPackageCtc,
    decimal AveragePackageCtc,
    string CurrencyCode,
    IReadOnlyList<PublicPlacementCompanyDto> FeaturedCompanies,
    IReadOnlyList<PublicAlumniHighlightDto> AlumniHighlights);

public sealed record PublicSeoDto(
    string Title,
    string MetaDescription,
    string MetaKeywords,
    string? OgImageUrl,
    string? CanonicalUrl,
    bool RobotsIndex,
    string SitemapPath);

public sealed record PublicCollegeWebsiteDto(
    PublicCollegeBrandDto College,
    WebsiteSiteConfigDto Config,
    IReadOnlyList<WebsiteNavigationItemDto> HeaderNavigation,
    IReadOnlyList<WebsiteNavigationItemDto> FooterNavigation,
    IReadOnlyList<PublicDepartmentDto> Departments,
    IReadOnlyList<PublicCourseDto> Courses,
    IReadOnlyList<PublicFacultyDto> Faculty,
    IReadOnlyList<PublicAdmissionCycleDto> AdmissionCycles,
    IReadOnlyList<WebsitePageDto> Pages,
    IReadOnlyList<WebsiteContentItemDto> News,
    IReadOnlyList<WebsiteContentItemDto> Events,
    IReadOnlyList<PublicAnnouncementDto> Announcements,
    IReadOnlyList<WebsiteMediaItemDto> PhotoGallery,
    IReadOnlyList<WebsiteMediaItemDto> VideoGallery,
    PublicPlacementHighlightsDto PlacementHighlights,
    IReadOnlyList<WebsiteDownloadItemDto> Downloads,
    PublicSeoDto Seo);

public sealed record SubmitContactFormRequest(
    string FullName,
    string Email,
    string? PhoneNumber,
    string Subject,
    string? DepartmentInterest,
    string Message);
