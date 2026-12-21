using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/roles")]
[Produces("application/json", "application/problem+json")]
public sealed class RolesController(IRoleManagementService roleManagementService) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Roles.Read)]
    [ProducesResponseType<PagedResponse<RoleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<RoleDto>>> GetRoles(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
        => Ok(await roleManagementService.GetRolesAsync(request, cancellationToken));

    [HttpGet("permissions")]
    [HasPermission(Permissions.Roles.Read)]
    [ProducesResponseType<IReadOnlyCollection<PermissionGroupDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<PermissionGroupDto>>> GetPermissionCatalog(CancellationToken cancellationToken)
        => Ok(await roleManagementService.GetPermissionCatalogAsync(cancellationToken));

    [HttpGet("{roleId:guid}")]
    [HasPermission(Permissions.Roles.Read)]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDetailDto>> GetRole(Guid roleId, CancellationToken cancellationToken)
        => Ok(await roleManagementService.GetRoleByIdAsync(roleId, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Roles.Create)]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RoleDetailDto>> CreateRole(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var role = await roleManagementService.CreateRoleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetRole), new { version = "1.0", roleId = role.Id }, role);
    }

    [HttpPut("{roleId:guid}")]
    [HasPermission(Permissions.Roles.Update)]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDetailDto>> UpdateRole(
        Guid roleId,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
        => Ok(await roleManagementService.UpdateRoleAsync(roleId, request, cancellationToken));

    [HttpDelete("{roleId:guid}")]
    [HasPermission(Permissions.Roles.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteRole(Guid roleId, CancellationToken cancellationToken)
    {
        await roleManagementService.DeleteRoleAsync(roleId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{roleId:guid}/permissions")]
    [HasPermission(Permissions.Roles.AssignPermissions)]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDetailDto>> AssignPermissions(
        Guid roleId,
        [FromBody] AssignRolePermissionsRequest request,
        CancellationToken cancellationToken)
        => Ok(await roleManagementService.AssignPermissionsAsync(roleId, request, cancellationToken));
}
