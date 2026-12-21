using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.SaasPlatform.Abstractions;
using CollegeERP.Application.SaasPlatform.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.SaasPlatform;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/saas/platform")]
[Produces("application/json", "application/problem+json")]
public sealed class SaasPlatformOperationsController(
    ISaasPlatformGovernanceService governanceService) : ControllerBase
{
    [HttpGet("maintenance")]
    [AllowAnonymous]
    [ProducesResponseType<MaintenanceStatusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MaintenanceStatusDto>> GetMaintenance(CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetMaintenanceStatusAsync(cancellationToken));

    [HttpPut("maintenance")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<MaintenanceStatusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MaintenanceStatusDto>> UpdateMaintenance(
        [FromBody] UpdateMaintenanceModeRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.UpdateMaintenanceStatusAsync(request, cancellationToken));

    [HttpGet("announcements")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<IReadOnlyList<PlatformAnnouncementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlatformAnnouncementDto>>> GetAllAnnouncements(CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetAllAnnouncementsAsync(cancellationToken));

    [HttpGet("announcements/active")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<PlatformAnnouncementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlatformAnnouncementDto>>> GetActiveAnnouncements(CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetActiveAnnouncementsForCurrentTenantAsync(cancellationToken));

    [HttpPost("announcements")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<PlatformAnnouncementDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlatformAnnouncementDto>> CreateAnnouncement(
        [FromBody] UpsertPlatformAnnouncementRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await governanceService.CreateAnnouncementAsync(request, cancellationToken));

    [HttpPut("announcements/{id:guid}")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<PlatformAnnouncementDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlatformAnnouncementDto>> UpdateAnnouncement(
        Guid id,
        [FromBody] UpsertPlatformAnnouncementRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.UpdateAnnouncementAsync(id, request, cancellationToken));

    [HttpDelete("announcements/{id:guid}")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAnnouncement(Guid id, CancellationToken cancellationToken = default)
    {
        await governanceService.DeleteAnnouncementAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("feature-flags")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<IReadOnlyList<PlatformFeatureFlagDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlatformFeatureFlagDto>>> GetFeatureFlags(CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetFeatureFlagsAsync(cancellationToken));

    [HttpPut("feature-flags")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<PlatformFeatureFlagDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlatformFeatureFlagDto>> UpsertFeatureFlag(
        [FromBody] UpsertPlatformFeatureFlagRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.UpsertFeatureFlagAsync(request, cancellationToken));

    [HttpGet("feature-flags/{flagKey}/evaluate")]
    [Authorize]
    [ProducesResponseType<FeatureFlagEvaluationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FeatureFlagEvaluationDto>> EvaluateFeatureFlag(
        string flagKey,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.EvaluateFeatureFlagAsync(flagKey, collegeId, cancellationToken));

    [HttpGet("audit-dashboard")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<PlatformAuditDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PlatformAuditDashboardDto>> GetAuditDashboard(
        [FromQuery] Guid? collegeId,
        [FromQuery] string? search,
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetPlatformAuditDashboardAsync(collegeId, search, days, cancellationToken));

    [HttpGet("tickets")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<SaasSupportTicketDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SaasSupportTicketDto>>> GetSupportTickets(
        [FromQuery] Guid? collegeId,
        [FromQuery] SaasTicketStatus? status,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetSupportTicketsAsync(collegeId, status, cancellationToken));

    [HttpGet("tickets/{ticketId:guid}")]
    [Authorize]
    [ProducesResponseType<SaasSupportTicketDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SaasSupportTicketDetailDto>> GetSupportTicketDetail(
        Guid ticketId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetSupportTicketDetailAsync(ticketId, collegeId, cancellationToken));

    [HttpPost("tickets")]
    [Authorize]
    [ProducesResponseType<SaasSupportTicketDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SaasSupportTicketDetailDto>> CreateSupportTicket(
        [FromBody] CreateSaasTicketRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await governanceService.CreateSupportTicketAsync(request, cancellationToken));

    [HttpPost("tickets/{ticketId:guid}/messages")]
    [Authorize]
    [ProducesResponseType<SaasSupportTicketDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SaasSupportTicketDetailDto>> AddTicketMessage(
        Guid ticketId,
        [FromBody] AddTicketMessageRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await governanceService.AddTicketMessageAsync(ticketId, request, cancellationToken));

    [HttpPut("tickets/{ticketId:guid}/status")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.SupportManage)]
    [ProducesResponseType<SaasSupportTicketDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SaasSupportTicketDto>> UpdateTicketStatus(
        Guid ticketId,
        [FromBody] UpdateTicketStatusRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.UpdateTicketStatusAsync(ticketId, request, cancellationToken));

    [HttpGet("offboarding")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<TenantOffboardingRequestDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantOffboardingRequestDto>>> GetOffboardingRequests(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.GetOffboardingRequestsAsync(collegeId, cancellationToken));

    [HttpPost("offboarding")]
    [Authorize]
    [ProducesResponseType<TenantOffboardingRequestDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TenantOffboardingRequestDto>> CreateOffboarding(
        [FromBody] CreateOffboardingRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await governanceService.CreateOffboardingRequestAsync(request, cancellationToken));

    [HttpPost("offboarding/{requestId:guid}/execute")]
    [Authorize]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<TenantOffboardingRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantOffboardingRequestDto>> ExecuteOffboarding(
        Guid requestId,
        [FromBody] ExecuteOffboardingRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.ExecuteOffboardingAsync(requestId, request, cancellationToken));

    [HttpPost("offboarding/{requestId:guid}/cancel")]
    [Authorize]
    [ProducesResponseType<TenantOffboardingRequestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantOffboardingRequestDto>> CancelOffboarding(
        Guid requestId,
        [FromBody] ExecuteOffboardingRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await governanceService.CancelOffboardingAsync(requestId, request, cancellationToken));
}
