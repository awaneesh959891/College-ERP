using System.Text;
using Asp.Versioning;
using CollegeERP.Application.Website.Abstractions;
using CollegeERP.Application.Website.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[AllowAnonymous]
[Route("api/v{version:apiVersion}/public/website")]
[Produces("application/json", "application/problem+json")]
public sealed class PublicWebsiteController(IPublicWebsiteService publicWebsiteService) : ControllerBase
{
    [HttpGet("colleges")]
    [ProducesResponseType<IReadOnlyList<PublicWebsiteDirectoryItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicWebsiteDirectoryItemDto>>> GetDirectory(
        CancellationToken cancellationToken = default)
        => Ok(await publicWebsiteService.GetDirectoryAsync(cancellationToken));

    [HttpGet("{slug}")]
    [ProducesResponseType<PublicCollegeWebsiteDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PublicCollegeWebsiteDto>> GetCollegeWebsite(
        string slug,
        CancellationToken cancellationToken = default)
        => Ok(await publicWebsiteService.GetCollegeWebsiteAsync(slug, cancellationToken));

    [HttpGet("{slug}/pages/{pageSlug}")]
    [ProducesResponseType<WebsitePageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsitePageDto>> GetPublishedPage(
        string slug,
        string pageSlug,
        CancellationToken cancellationToken = default)
        => Ok(await publicWebsiteService.GetPublishedPageAsync(slug, pageSlug, cancellationToken));

    [HttpGet("{slug}/content/{contentSlug}")]
    [ProducesResponseType<WebsiteContentItemDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteContentItemDto>> GetPublishedContent(
        string slug,
        string contentSlug,
        CancellationToken cancellationToken = default)
        => Ok(await publicWebsiteService.GetPublishedContentAsync(slug, contentSlug, cancellationToken));

    [HttpGet("{slug}/logo")]
    public async Task<IActionResult> GetCollegeLogo(
        string slug,
        CancellationToken cancellationToken = default)
    {
        var logo = await publicWebsiteService.GetCollegeLogoAsync(slug, cancellationToken);
        return File(logo.ContentBytes, logo.ContentType, logo.FileName);
    }

    [HttpGet("{slug}/media/{mediaId:guid}/file")]
    public async Task<IActionResult> GetMediaFile(
        string slug,
        Guid mediaId,
        CancellationToken cancellationToken = default)
    {
        var media = await publicWebsiteService.GetPublishedMediaFileAsync(slug, mediaId, cancellationToken);
        return File(media.ContentBytes, media.ContentType, media.FileName);
    }

    [HttpGet("{slug}/downloads/{downloadId:guid}/file")]
    public async Task<IActionResult> DownloadResource(
        string slug,
        Guid downloadId,
        CancellationToken cancellationToken = default)
    {
        var file = await publicWebsiteService.DownloadPublishedResourceAsync(slug, downloadId, cancellationToken);
        return File(file.ContentBytes, file.ContentType, file.FileName);
    }

    [HttpPost("{slug}/contact")]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType<WebsiteContactSubmissionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteContactSubmissionDto>> SubmitContactForm(
        string slug,
        [FromBody] SubmitContactFormRequest request,
        CancellationToken cancellationToken = default)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var created = await publicWebsiteService.SubmitContactFormAsync(slug, request, ip, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpGet("{slug}/sitemap.xml")]
    [Produces("application/xml")]
    public async Task<IActionResult> GetSitemapXml(
        string slug,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var xml = await publicWebsiteService.BuildSitemapXmlAsync(slug, baseUrl, cancellationToken);
        return Content(xml, "application/xml", Encoding.UTF8);
    }
}
