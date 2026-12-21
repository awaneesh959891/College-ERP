using Asp.Versioning;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/profile")]
[Produces("application/json", "application/problem+json")]
public sealed class ProfileController(IProfileService profileService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentUserDto>> GetProfile(CancellationToken cancellationToken)
        => Ok(await profileService.GetProfileAsync(cancellationToken));

    [HttpPut]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentUserDto>> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
        => Ok(await profileService.UpdateProfileAsync(request, cancellationToken));

    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await profileService.ChangePasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("mfa/setup")]
    [ProducesResponseType<MfaSetupDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MfaSetupDto>> GetMfaSetup(
        [FromQuery] bool resetKey = false,
        CancellationToken cancellationToken = default)
        => Ok(await profileService.GetMfaSetupAsync(resetKey, cancellationToken));

    [HttpPost("mfa/enable")]
    [ProducesResponseType<MfaRecoveryCodesDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MfaRecoveryCodesDto>> EnableMfa(
        [FromBody] EnableMfaRequest request,
        CancellationToken cancellationToken)
        => Ok(await profileService.EnableMfaAsync(request, cancellationToken));

    [HttpPost("mfa/disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DisableMfa(
        [FromBody] DisableMfaRequest request,
        CancellationToken cancellationToken)
    {
        await profileService.DisableMfaAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("mfa/recovery-codes")]
    [ProducesResponseType<MfaRecoveryCodesDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MfaRecoveryCodesDto>> RegenerateRecoveryCodes(CancellationToken cancellationToken)
        => Ok(await profileService.RegenerateRecoveryCodesAsync(cancellationToken));

    [HttpGet("sessions")]
    [ProducesResponseType<IReadOnlyCollection<UserSessionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<UserSessionDto>>> GetActiveSessions(CancellationToken cancellationToken)
        => Ok(await profileService.GetActiveSessionsAsync(cancellationToken));

    [HttpDelete("sessions/{sessionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken cancellationToken)
    {
        await profileService.RevokeSessionAsync(sessionId, cancellationToken);
        return NoContent();
    }

    [HttpPost("sessions/revoke-others")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokeOtherSessions(CancellationToken cancellationToken)
    {
        await profileService.RevokeOtherSessionsAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("login-history")]
    [ProducesResponseType<PagedResponse<LoginHistoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<LoginHistoryDto>>> GetLoginHistory(
        [FromQuery] LoginHistoryFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await profileService.GetMyLoginHistoryAsync(request, cancellationToken));
}
