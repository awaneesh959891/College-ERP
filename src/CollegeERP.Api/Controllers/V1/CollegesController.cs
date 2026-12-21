using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/colleges")]
[Produces("application/json", "application/problem+json")]
public sealed class CollegesController(
    ICollegeManagementService collegeService,
    ITenantDataExportService exportService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CollegeDetailDto>> Register(
        [FromBody] RegisterCollegeRequest request,
        CancellationToken cancellationToken)
    {
        var created = await collegeService.RegisterCollegeAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { version = "1.0", collegeId = created.Id }, created);
    }

    [HttpGet]
    [Authorize]
    [HasPermission(Permissions.Colleges.Read)]
    [ProducesResponseType<PagedResponse<CollegeListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CollegeListItemDto>>> GetColleges(
        [FromQuery] CollegeFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await collegeService.GetCollegesAsync(request, cancellationToken));

    [HttpGet("current")]
    [Authorize]
    [HasPermission(Permissions.Tenant.ProfileRead)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> GetCurrent(CancellationToken cancellationToken)
        => Ok(await collegeService.GetCurrentCollegeAsync(cancellationToken));

    [HttpGet("{collegeId:guid}")]
    [Authorize]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> GetById(
        Guid collegeId,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Tenant.ProfileRead);
        return Ok(await collegeService.GetCollegeByIdAsync(collegeId, cancellationToken));
    }

    [HttpPost]
    [Authorize]
    [HasPermission(Permissions.Colleges.Create)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CollegeDetailDto>> Create(
        [FromBody] CreateCollegeRequest request,
        CancellationToken cancellationToken)
    {
        var created = await collegeService.CreateCollegeAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { version = "1.0", collegeId = created.Id }, created);
    }

    [HttpPost("{collegeId:guid}/approve")]
    [Authorize]
    [HasPermission(Permissions.Colleges.Approve)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> Approve(
        Guid collegeId,
        [FromBody] ApproveCollegeRequest request,
        CancellationToken cancellationToken)
        => Ok(await collegeService.ApproveCollegeAsync(collegeId, request, cancellationToken));

    [HttpPost("{collegeId:guid}/reject")]
    [Authorize]
    [HasPermission(Permissions.Colleges.Approve)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> Reject(
        Guid collegeId,
        [FromBody] RejectCollegeRequest request,
        CancellationToken cancellationToken)
        => Ok(await collegeService.RejectCollegeAsync(collegeId, request, cancellationToken));

    [HttpPost("{collegeId:guid}/activate")]
    [Authorize]
    [HasPermission(Permissions.Colleges.ManageStatus)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> Activate(Guid collegeId, CancellationToken cancellationToken)
        => Ok(await collegeService.ActivateCollegeAsync(collegeId, cancellationToken));

    [HttpPost("{collegeId:guid}/deactivate")]
    [Authorize]
    [HasPermission(Permissions.Colleges.ManageStatus)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> Deactivate(Guid collegeId, CancellationToken cancellationToken)
        => Ok(await collegeService.DeactivateCollegeAsync(collegeId, cancellationToken));

    [HttpPost("{collegeId:guid}/suspend")]
    [Authorize]
    [HasPermission(Permissions.Colleges.ManageStatus)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> Suspend(
        Guid collegeId,
        [FromBody] SuspendCollegeRequest request,
        CancellationToken cancellationToken)
        => Ok(await collegeService.SuspendCollegeAsync(collegeId, request, cancellationToken));

    [HttpPost("{collegeId:guid}/resume")]
    [Authorize]
    [HasPermission(Permissions.Colleges.ManageStatus)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> Resume(Guid collegeId, CancellationToken cancellationToken)
        => Ok(await collegeService.ResumeCollegeAsync(collegeId, cancellationToken));

    [HttpPut("{collegeId:guid}/profile")]
    [Authorize]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> UpdateProfile(
        Guid collegeId,
        [FromBody] UpdateCollegeProfileRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        return Ok(await collegeService.UpdateProfileAsync(collegeId, request, cancellationToken));
    }

    [HttpPut("{collegeId:guid}/contact")]
    [Authorize]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> UpdateContact(
        Guid collegeId,
        [FromBody] UpdateCollegeContactRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        return Ok(await collegeService.UpdateContactAsync(collegeId, request, cancellationToken));
    }

    [HttpPut("{collegeId:guid}/branding")]
    [Authorize]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> UpdateBranding(
        Guid collegeId,
        [FromBody] UpdateCollegeBrandingRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        return Ok(await collegeService.UpdateBrandingAsync(collegeId, request, cancellationToken));
    }

    [HttpPost("{collegeId:guid}/logo")]
    [Authorize]
    [RequestSizeLimit(2_500_000)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> UploadLogo(
        Guid collegeId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        await using var stream = file.OpenReadStream();
        return Ok(await collegeService.UploadLogoAsync(collegeId, file.FileName, file.ContentType, stream, cancellationToken));
    }

    [HttpGet("{collegeId:guid}/logo")]
    [Authorize]
    public async Task<IActionResult> GetLogo(Guid collegeId, CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Tenant.ProfileRead);
        var file = await collegeService.GetLogoAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPut("{collegeId:guid}/academic-config")]
    [Authorize]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> UpdateAcademicConfig(
        Guid collegeId,
        [FromBody] UpdateAcademicConfigRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        return Ok(await collegeService.UpdateAcademicConfigAsync(collegeId, request, cancellationToken));
    }

    [HttpPut("{collegeId:guid}/onboarding")]
    [Authorize]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> UpdateOnboarding(
        Guid collegeId,
        [FromBody] UpdateOnboardingStepRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        return Ok(await collegeService.UpdateOnboardingStepAsync(collegeId, request, cancellationToken));
    }

    [HttpGet("{collegeId:guid}/campuses")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<CampusDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CampusDto>>> GetCampuses(Guid collegeId, CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Tenant.ProfileRead);
        return Ok(await collegeService.GetCampusesAsync(collegeId, cancellationToken));
    }

    [HttpPost("{collegeId:guid}/campuses")]
    [Authorize]
    [ProducesResponseType<CampusDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CampusDto>> CreateCampus(
        Guid collegeId,
        [FromBody] CreateCampusRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        var created = await collegeService.CreateCampusAsync(collegeId, request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("{collegeId:guid}/campuses/{campusId:guid}")]
    [Authorize]
    [ProducesResponseType<CampusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CampusDto>> UpdateCampus(
        Guid collegeId,
        Guid campusId,
        [FromBody] UpdateCampusRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        return Ok(await collegeService.UpdateCampusAsync(collegeId, campusId, request, cancellationToken));
    }

    [HttpDelete("{collegeId:guid}/campuses/{campusId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCampus(Guid collegeId, Guid campusId, CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.ProfileManage);
        await collegeService.DeleteCampusAsync(collegeId, campusId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{collegeId:guid}/settings")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<CollegeSettingDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CollegeSettingDto>>> GetSettings(
        Guid collegeId,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Tenant.SettingsManage, Permissions.Tenant.ProfileRead);
        return Ok(await collegeService.GetSettingsAsync(collegeId, cancellationToken));
    }

    [HttpPut("{collegeId:guid}/settings")]
    [Authorize]
    [ProducesResponseType<CollegeSettingDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeSettingDto>> UpsertSetting(
        Guid collegeId,
        [FromBody] UpsertCollegeSettingRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.SettingsManage);
        return Ok(await collegeService.UpsertSettingAsync(collegeId, request, cancellationToken));
    }

    [HttpDelete("{collegeId:guid}/settings/{settingId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSetting(
        Guid collegeId,
        Guid settingId,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Create, Permissions.Tenant.SettingsManage);
        await collegeService.DeleteSettingAsync(collegeId, settingId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{collegeId:guid}/assign-admin")]
    [Authorize]
    [HasPermission(Permissions.Colleges.AssignAdmin)]
    [ProducesResponseType<CollegeDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeDetailDto>> AssignAdmin(
        Guid collegeId,
        [FromBody] AssignCollegeAdminRequest request,
        CancellationToken cancellationToken)
        => Ok(await collegeService.AssignCollegeAdminAsync(collegeId, request, cancellationToken));

    [HttpGet("{collegeId:guid}/audit-logs")]
    [Authorize]
    [ProducesResponseType<PagedResponse<AuditLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AuditLogDto>>> GetAuditLogs(
        Guid collegeId,
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Security.AuditRead);
        return Ok(await collegeService.GetTenantAuditLogsAsync(collegeId, request, cancellationToken));
    }

    [HttpGet("{collegeId:guid}/exports")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<TenantDataExportDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantDataExportDto>>> GetExports(
        Guid collegeId,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Tenant.ExportManage);
        return Ok(await exportService.GetExportsAsync(collegeId, cancellationToken));
    }

    [HttpPost("{collegeId:guid}/exports")]
    [Authorize]
    [ProducesResponseType<TenantDataExportDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TenantDataExportDto>> RequestExport(
        Guid collegeId,
        [FromBody] CreateTenantDataExportRequest request,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Tenant.ExportManage);
        var export = await exportService.RequestExportAsync(collegeId, request, cancellationToken);
        return Created(string.Empty, export);
    }

    [HttpGet("{collegeId:guid}/exports/{exportId:guid}/download")]
    [Authorize]
    public async Task<IActionResult> DownloadExport(
        Guid collegeId,
        Guid exportId,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(Permissions.Colleges.Read, Permissions.Tenant.ExportManage);
        var archive = await exportService.DownloadExportAsync(collegeId, exportId, cancellationToken);
        return File(archive.Content, archive.ContentType, archive.FileName);
    }

    private void EnsureAnyPermission(params string[] allowedPermissions)
    {
        var userPerms = User.FindAll("perm").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!allowedPermissions.Any(userPerms.Contains))
        {
            throw new CollegeERP.Application.Common.Exceptions.ForbiddenAccessException();
        }
    }
}
