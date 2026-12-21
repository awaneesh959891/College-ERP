using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Website.Abstractions;
using CollegeERP.Application.Website.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Website;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/website/cms")]
[Produces("application/json", "application/problem+json")]
public sealed class WebsiteCmsController(IWebsiteCmsService cmsService) : ControllerBase
{
    [HttpGet("overview")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<WebsiteCmsOverviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteCmsOverviewDto>> GetOverview(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetOverviewAsync(collegeId, cancellationToken));

    [HttpGet("config")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<WebsiteSiteConfigDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteSiteConfigDto>> GetConfig(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetConfigAsync(collegeId, cancellationToken));

    [HttpPut("config")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteSiteConfigDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteSiteConfigDto>> UpdateConfig(
        [FromBody] UpdateWebsiteSiteConfigRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.UpdateConfigAsync(request, cancellationToken));

    [HttpPost("config/publish")]
    [HasPermission(Permissions.Website.Publish)]
    [ProducesResponseType<WebsiteSiteConfigDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteSiteConfigDto>> SetSitePublished(
        [FromBody] PublishSiteRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.SetSitePublishedAsync(request, cancellationToken));

    [HttpGet("navigation")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<IReadOnlyList<WebsiteNavigationItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsiteNavigationItemDto>>> GetNavigation(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetNavigationAsync(collegeId, cancellationToken));

    [HttpPost("navigation")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteNavigationItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteNavigationItemDto>> CreateNavigation(
        [FromBody] UpsertWebsiteNavigationRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await cmsService.CreateNavigationAsync(request, cancellationToken));

    [HttpPut("navigation/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteNavigationItemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteNavigationItemDto>> UpdateNavigation(
        Guid id,
        [FromBody] UpsertWebsiteNavigationRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.UpdateNavigationAsync(id, request, cancellationToken));

    [HttpDelete("navigation/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteNavigation(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        await cmsService.DeleteNavigationAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("pages")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<IReadOnlyList<WebsitePageDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsitePageDto>>> GetPages(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetPagesAsync(collegeId, cancellationToken));

    [HttpPost("pages")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsitePageDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsitePageDto>> CreatePage(
        [FromBody] UpsertWebsitePageRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await cmsService.CreatePageAsync(request, cancellationToken));

    [HttpPut("pages/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsitePageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsitePageDto>> UpdatePage(
        Guid id,
        [FromBody] UpsertWebsitePageRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.UpdatePageAsync(id, request, cancellationToken));

    [HttpDelete("pages/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeletePage(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        await cmsService.DeletePageAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("pages/{id:guid}/workflow")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsitePageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsitePageDto>> TransitionPageWorkflow(
        Guid id,
        [FromBody] ContentWorkflowTransitionRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.TransitionPageWorkflowAsync(id, request, cancellationToken));

    [HttpGet("content")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<IReadOnlyList<WebsiteContentItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsiteContentItemDto>>> GetContent(
        [FromQuery] Guid? collegeId,
        [FromQuery] WebsiteContentType? contentType,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetContentAsync(collegeId, contentType, cancellationToken));

    [HttpPost("content")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteContentItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteContentItemDto>> CreateContent(
        [FromBody] UpsertWebsiteContentRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await cmsService.CreateContentAsync(request, cancellationToken));

    [HttpPut("content/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteContentItemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteContentItemDto>> UpdateContent(
        Guid id,
        [FromBody] UpsertWebsiteContentRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.UpdateContentAsync(id, request, cancellationToken));

    [HttpDelete("content/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteContent(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        await cmsService.DeleteContentAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("content/{id:guid}/workflow")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteContentItemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteContentItemDto>> TransitionContentWorkflow(
        Guid id,
        [FromBody] ContentWorkflowTransitionRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.TransitionContentWorkflowAsync(id, request, cancellationToken));

    [HttpGet("media")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<IReadOnlyList<WebsiteMediaItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsiteMediaItemDto>>> GetMedia(
        [FromQuery] Guid? collegeId,
        [FromQuery] WebsiteMediaType? mediaType,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetMediaAsync(collegeId, mediaType, cancellationToken));

    [HttpPost("media")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteMediaItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteMediaItemDto>> CreateMedia(
        [FromBody] UpsertWebsiteMediaRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await cmsService.CreateMediaAsync(request, cancellationToken));

    [HttpPost("media/upload")]
    [HasPermission(Permissions.Website.Manage)]
    [RequestSizeLimit(10_500_000)]
    [ProducesResponseType<WebsiteMediaItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteMediaItemDto>> UploadPhoto(
        [FromForm] Guid? collegeId,
        [FromForm] string title,
        [FromForm] string? description,
        [FromForm] string albumName,
        [FromForm] string altText,
        [FromForm] int displayOrder,
        [FromForm] bool isFeatured,
        [FromForm] bool isPublished,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        await using var stream = file.OpenReadStream();
        var item = await cmsService.UploadPhotoMediaAsync(
            collegeId, title, description, albumName, altText,
            displayOrder, isFeatured, isPublished,
            file.FileName, file.ContentType, file.Length, stream, cancellationToken);
        return Created(string.Empty, item);
    }

    [HttpPut("media/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteMediaItemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteMediaItemDto>> UpdateMedia(
        Guid id,
        [FromBody] UpsertWebsiteMediaRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.UpdateMediaAsync(id, request, cancellationToken));

    [HttpDelete("media/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteMedia(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        await cmsService.DeleteMediaAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("downloads")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<IReadOnlyList<WebsiteDownloadItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsiteDownloadItemDto>>> GetDownloads(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetDownloadsAsync(collegeId, cancellationToken));

    [HttpPost("downloads")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteDownloadItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteDownloadItemDto>> CreateDownload(
        [FromBody] UpsertWebsiteDownloadRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await cmsService.CreateDownloadAsync(request, cancellationToken));

    [HttpPost("downloads/upload")]
    [HasPermission(Permissions.Website.Manage)]
    [RequestSizeLimit(16_000_000)]
    [ProducesResponseType<WebsiteDownloadItemDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteDownloadItemDto>> UploadDownload(
        [FromForm] Guid? collegeId,
        [FromForm] string title,
        [FromForm] string category,
        [FromForm] string? description,
        [FromForm] int displayOrder,
        [FromForm] bool isPublished,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        await using var stream = file.OpenReadStream();
        var item = await cmsService.UploadDownloadFileAsync(
            collegeId, title, category, description, displayOrder, isPublished,
            file.FileName, file.ContentType, file.Length, stream, cancellationToken);
        return Created(string.Empty, item);
    }

    [HttpPut("downloads/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteDownloadItemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteDownloadItemDto>> UpdateDownload(
        Guid id,
        [FromBody] UpsertWebsiteDownloadRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.UpdateDownloadAsync(id, request, cancellationToken));

    [HttpDelete("downloads/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDownload(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        await cmsService.DeleteDownloadAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("contacts")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<IReadOnlyList<WebsiteContactSubmissionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsiteContactSubmissionDto>>> GetContacts(
        [FromQuery] Guid? collegeId,
        [FromQuery] ContactInquiryStatus? status,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.GetContactSubmissionsAsync(collegeId, status, cancellationToken));

    [HttpPut("contacts/{id:guid}")]
    [HasPermission(Permissions.Website.Manage)]
    [ProducesResponseType<WebsiteContactSubmissionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteContactSubmissionDto>> UpdateContact(
        Guid id,
        [FromBody] UpdateContactSubmissionRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await cmsService.UpdateContactSubmissionAsync(id, request, cancellationToken));

    [HttpGet("seo/sitemap-preview")]
    [HasPermission(Permissions.Website.Read)]
    [ProducesResponseType<WebsiteSitemapPreviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteSitemapPreviewDto>> GetSitemapPreview(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        return Ok(await cmsService.GetSitemapPreviewAsync(collegeId, baseUrl, cancellationToken));
    }
}
