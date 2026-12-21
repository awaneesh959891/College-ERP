using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/saas")]
[Authorize]
[Produces("application/json", "application/problem+json")]
public sealed class SaasDashboardController(ISaasDashboardService dashboardService) : ControllerBase
{
    [HttpGet("dashboard")]
    [HasPermission(Permissions.Colleges.Read)]
    [ProducesResponseType<SaasDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SaasDashboardDto>> GetDashboard(CancellationToken cancellationToken)
        => Ok(await dashboardService.GetDashboardAsync(cancellationToken));
}
