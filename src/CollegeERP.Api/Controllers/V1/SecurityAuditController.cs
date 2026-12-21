using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/security")]
[Produces("application/json", "application/problem+json")]
public sealed class SecurityAuditController(ISecurityAuditService securityAuditService) : ControllerBase
{
    [HttpGet("login-history")]
    [HasPermission(Permissions.Security.LoginHistoryRead)]
    [ProducesResponseType<PagedResponse<LoginHistoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<LoginHistoryDto>>> GetLoginHistory(
        [FromQuery] LoginHistoryFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await securityAuditService.GetLoginHistoryAsync(request, cancellationToken));

    [HttpGet("audit-logs")]
    [HasPermission(Permissions.Security.AuditRead)]
    [ProducesResponseType<PagedResponse<AuditLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AuditLogDto>>> GetSecurityAuditLogs(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
        => Ok(await securityAuditService.GetSecurityAuditLogsAsync(request, cancellationToken));
}
