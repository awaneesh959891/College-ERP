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
[Route("api/v{version:apiVersion}/users")]
[Produces("application/json", "application/problem+json")]
public sealed class UsersController(IUserManagementService userManagementService) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Users.Read)]
    [ProducesResponseType<PagedResponse<UserListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<UserListItemDto>>> GetUsers(
        [FromQuery] UserFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await userManagementService.GetUsersAsync(request, cancellationToken));

    [HttpGet("invitations")]
    [HasPermission(Permissions.Users.Read)]
    [ProducesResponseType<PagedResponse<InvitationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<InvitationDto>>> GetInvitations(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
        => Ok(await userManagementService.GetInvitationsAsync(request, cancellationToken));

    [HttpPost("invitations")]
    [HasPermission(Permissions.Users.Invite)]
    [ProducesResponseType<InvitationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<InvitationDto>> InviteUser(
        [FromBody] InviteUserRequest request,
        CancellationToken cancellationToken)
    {
        var invitation = await userManagementService.InviteUserAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, invitation);
    }

    [HttpDelete("invitations/{invitationId:guid}")]
    [HasPermission(Permissions.Users.Invite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokeInvitation(Guid invitationId, CancellationToken cancellationToken)
    {
        await userManagementService.RevokeInvitationAsync(invitationId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{userId:guid}")]
    [HasPermission(Permissions.Users.Read)]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailDto>> GetUser(Guid userId, CancellationToken cancellationToken)
        => Ok(await userManagementService.GetUserByIdAsync(userId, cancellationToken));

    [HttpPut("{userId:guid}")]
    [HasPermission(Permissions.Users.Update)]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailDto>> UpdateUser(
        Guid userId,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
        => Ok(await userManagementService.UpdateUserAsync(userId, request, cancellationToken));

    [HttpPut("{userId:guid}/roles")]
    [HasPermission(Permissions.Users.ManageRoles)]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailDto>> AssignRoles(
        Guid userId,
        [FromBody] AssignUserRolesRequest request,
        CancellationToken cancellationToken)
        => Ok(await userManagementService.AssignRolesAsync(userId, request, cancellationToken));

    [HttpPost("{userId:guid}/lockout")]
    [HasPermission(Permissions.Users.ManageStatus)]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailDto>> SetLockout(
        Guid userId,
        [FromBody] LockUserRequest request,
        CancellationToken cancellationToken)
        => Ok(await userManagementService.SetLockoutAsync(userId, request, cancellationToken));

    [HttpPost("{userId:guid}/revoke-sessions")]
    [HasPermission(Permissions.Sessions.ManageAll)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokeUserSessions(Guid userId, CancellationToken cancellationToken)
    {
        await userManagementService.RevokeUserSessionsAsync(userId, cancellationToken);
        return NoContent();
    }
}
