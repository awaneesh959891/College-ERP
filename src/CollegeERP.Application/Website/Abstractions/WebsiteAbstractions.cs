using CollegeERP.Application.Website.Dtos;
using CollegeERP.Domain.Website;

namespace CollegeERP.Application.Website.Abstractions;

public interface IWebsiteCmsService
{
    Task<WebsiteCmsOverviewDto> GetOverviewAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<WebsiteSiteConfigDto> GetConfigAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<WebsiteSiteConfigDto> UpdateConfigAsync(UpdateWebsiteSiteConfigRequest request, CancellationToken cancellationToken = default);
    Task<WebsiteSiteConfigDto> SetSitePublishedAsync(PublishSiteRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebsiteNavigationItemDto>> GetNavigationAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<WebsiteNavigationItemDto> CreateNavigationAsync(UpsertWebsiteNavigationRequest request, CancellationToken cancellationToken = default);
    Task<WebsiteNavigationItemDto> UpdateNavigationAsync(Guid itemId, UpsertWebsiteNavigationRequest request, CancellationToken cancellationToken = default);
    Task DeleteNavigationAsync(Guid itemId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebsitePageDto>> GetPagesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<WebsitePageDto> CreatePageAsync(UpsertWebsitePageRequest request, CancellationToken cancellationToken = default);
    Task<WebsitePageDto> UpdatePageAsync(Guid pageId, UpsertWebsitePageRequest request, CancellationToken cancellationToken = default);
    Task DeletePageAsync(Guid pageId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<WebsitePageDto> TransitionPageWorkflowAsync(Guid pageId, ContentWorkflowTransitionRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebsiteContentItemDto>> GetContentAsync(Guid? collegeId, WebsiteContentType? contentType, CancellationToken cancellationToken = default);
    Task<WebsiteContentItemDto> CreateContentAsync(UpsertWebsiteContentRequest request, CancellationToken cancellationToken = default);
    Task<WebsiteContentItemDto> UpdateContentAsync(Guid itemId, UpsertWebsiteContentRequest request, CancellationToken cancellationToken = default);
    Task DeleteContentAsync(Guid itemId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<WebsiteContentItemDto> TransitionContentWorkflowAsync(Guid itemId, ContentWorkflowTransitionRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebsiteMediaItemDto>> GetMediaAsync(Guid? collegeId, WebsiteMediaType? mediaType, CancellationToken cancellationToken = default);
    Task<WebsiteMediaItemDto> CreateMediaAsync(UpsertWebsiteMediaRequest request, CancellationToken cancellationToken = default);
    Task<WebsiteMediaItemDto> UploadPhotoMediaAsync(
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
        CancellationToken cancellationToken = default);
    Task<WebsiteMediaItemDto> UpdateMediaAsync(Guid mediaId, UpsertWebsiteMediaRequest request, CancellationToken cancellationToken = default);
    Task DeleteMediaAsync(Guid mediaId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebsiteDownloadItemDto>> GetDownloadsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<WebsiteDownloadItemDto> CreateDownloadAsync(UpsertWebsiteDownloadRequest request, CancellationToken cancellationToken = default);
    Task<WebsiteDownloadItemDto> UploadDownloadFileAsync(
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
        CancellationToken cancellationToken = default);
    Task<WebsiteDownloadItemDto> UpdateDownloadAsync(Guid downloadId, UpsertWebsiteDownloadRequest request, CancellationToken cancellationToken = default);
    Task DeleteDownloadAsync(Guid downloadId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebsiteContactSubmissionDto>> GetContactSubmissionsAsync(Guid? collegeId, ContactInquiryStatus? status, CancellationToken cancellationToken = default);
    Task<WebsiteContactSubmissionDto> UpdateContactSubmissionAsync(Guid submissionId, UpdateContactSubmissionRequest request, CancellationToken cancellationToken = default);

    Task<WebsiteSitemapPreviewDto> GetSitemapPreviewAsync(Guid? collegeId, string baseUrl, CancellationToken cancellationToken = default);
}

public interface IPublicWebsiteService
{
    Task<IReadOnlyList<PublicWebsiteDirectoryItemDto>> GetDirectoryAsync(CancellationToken cancellationToken = default);
    Task<PublicCollegeWebsiteDto> GetCollegeWebsiteAsync(string slug, CancellationToken cancellationToken = default);
    Task<WebsitePageDto> GetPublishedPageAsync(string slug, string pageSlug, CancellationToken cancellationToken = default);
    Task<WebsiteContentItemDto> GetPublishedContentAsync(string slug, string contentSlug, CancellationToken cancellationToken = default);
    Task<WebsiteBinaryFileDto> GetCollegeLogoAsync(string slug, CancellationToken cancellationToken = default);
    Task<WebsiteBinaryFileDto> GetPublishedMediaFileAsync(string slug, Guid mediaId, CancellationToken cancellationToken = default);
    Task<WebsiteBinaryFileDto> DownloadPublishedResourceAsync(string slug, Guid downloadId, CancellationToken cancellationToken = default);
    Task<WebsiteContactSubmissionDto> SubmitContactFormAsync(string slug, SubmitContactFormRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<string> BuildSitemapXmlAsync(string slug, string baseUrl, CancellationToken cancellationToken = default);
}
