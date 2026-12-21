using System.Security.Claims;
using Asp.Versioning;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
[Produces("application/json", "application/problem+json")]
public sealed class AuthController(
    IAuthService authService,
    IAntiforgery antiforgery,
    IOptions<SecurityOptions> securityOptions,
    UserManager<ApplicationUser> userManager,
    CollegeErpDbContext dbContext,
    ITenantExecutionScope tenantExecutionScope,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ControllerBase
{
    [HttpGet("csrf-token")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult GetCsrfToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/"
        });
        return NoContent();
    }

    [HttpGet("bootstrap-status")]
    [AllowAnonymous]
    [ProducesResponseType<BootstrapStatusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BootstrapStatusDto>> GetBootstrapStatus(CancellationToken cancellationToken)
        => Ok(await authService.GetBootstrapStatusAsync(cancellationToken));

    [HttpPost("bootstrap-admin")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CurrentUserDto>> BootstrapSuperAdmin(
        [FromBody] BootstrapAdminRequest request,
        CancellationToken cancellationToken)
    {
        var user = await authService.BootstrapSuperAdminAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetMe), new { version = "1.0" }, user);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType<LoginResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LoginResultDto>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
        => Ok(await authService.LoginAsync(request, cancellationToken));

    [HttpPost("mfa/verify")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType<LoginResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LoginResultDto>> VerifyMfa(
        [FromBody] MfaVerifyRequest request,
        CancellationToken cancellationToken)
        => Ok(await authService.VerifyMfaAsync(request, cancellationToken));

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentUserDto>> GetMe(CancellationToken cancellationToken)
    {
        var user = await authService.GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(user);
    }

    [HttpPost("accept-invitation")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AcceptInvitation(
        [FromBody] AcceptInvitationRequest request,
        CancellationToken cancellationToken)
    {
        await authService.AcceptInvitationAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        await authService.VerifyEmailAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResendVerification(
        [FromBody] ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ResendVerificationAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ForgotPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("external-providers")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyCollection<ExternalProviderDto>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyCollection<ExternalProviderDto>> GetExternalProviders()
        => Ok(authService.GetExternalProviders());

    [HttpGet("external-login/{scheme}")]
    [AllowAnonymous]
    public IActionResult ExternalLogin(string scheme)
    {
        var providers = authService.GetExternalProviders();
        if (!providers.Any(p => string.Equals(p.Scheme, scheme, StringComparison.OrdinalIgnoreCase)))
        {
            throw new NotFoundException("ExternalIdentityProvider", scheme);
        }

        var redirectUrl = Url.Action(nameof(ExternalCallback), new { version = "1.0" });
        var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
        return Challenge(properties, scheme);
    }

    [HttpGet("external-callback")]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalCallback(CancellationToken cancellationToken)
    {
        var clientBase = securityOptions.Value.ClientAppBaseUrl.TrimEnd('/');
        var externalResult = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
        if (!externalResult.Succeeded || externalResult.Principal is null)
        {
            return Redirect($"{clientBase}/auth/login?error=external_auth_failed");
        }

        var email = externalResult.Principal.FindFirstValue(ClaimTypes.Email)
                    ?? externalResult.Principal.FindFirstValue("email");

        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        if (string.IsNullOrWhiteSpace(email))
        {
            return Redirect($"{clientBase}/auth/login?error=external_email_missing");
        }

        var user = await userManager.FindByEmailAsync(email.Trim().ToLowerInvariant());
        if (user is null || user.IsDeleted || !user.IsActive || await userManager.IsLockedOutAsync(user))
        {
            return Redirect($"{clientBase}/auth/login?error=external_account_not_authorized");
        }

        if (user.TenantId.HasValue)
        {
            var collegeActive = await dbContext.Colleges
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(c => c.Id == user.TenantId.Value && !c.IsDeleted &&
                    (c.Status == CollegeStatus.Active || c.Status == CollegeStatus.Onboarding), cancellationToken);
            if (!collegeActive)
            {
                return Redirect($"{clientBase}/auth/login?error=external_tenant_unavailable");
            }
        }

        var now = dateTimeProvider.UtcNow;
        var expiresAt = now.AddHours(Math.Max(1, securityOptions.Value.SessionLifetimeHours));
        var userAgent = Request.Headers.UserAgent.ToString();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var session = UserSession.Create(
            user.Id,
            user.TenantId,
            Guid.NewGuid().ToString("N"),
            "External OIDC SSO",
            string.IsNullOrWhiteSpace(userAgent) ? "Unknown" : userAgent,
            ipAddress,
            now,
            expiresAt);

        using (user.TenantId.HasValue
                   ? tenantExecutionScope.BeginTenantScope(user.TenantId.Value)
                   : tenantExecutionScope.BeginPlatformScope())
        {
            dbContext.UserSessions.Add(session);
            user.LastLoginAtUtc = now;
            user.LastLoginIp = ipAddress;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var roleRecords = await (
            from ur in dbContext.UserRoles
            join r in dbContext.Roles on ur.RoleId equals r.Id
            where ur.UserId == user.Id
            select new { r.Id, r.Name }
        ).ToListAsync(cancellationToken);

        var roleIds = roleRecords.Select(r => r.Id).ToList();
        var permissions = await (
            from rp in dbContext.RolePermissions
            join p in dbContext.Permissions on rp.PermissionId equals p.Id
            where roleIds.Contains(rp.RoleId)
            select p.Code
        ).Distinct().ToListAsync(cancellationToken);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email ?? user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new("sid", session.Id.ToString())
        };
        if (user.TenantId.HasValue)
        {
            claims.Add(new Claim("tenant_id", user.TenantId.Value.ToString()));
        }
        foreach (var r in roleRecords.Where(x => !string.IsNullOrWhiteSpace(x.Name)))
        {
            claims.Add(new Claim(ClaimTypes.Role, r.Name!));
        }
        foreach (var perm in permissions)
        {
            claims.Add(new Claim("perm", perm));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme));
        await HttpContext.SignInAsync(IdentityConstants.ApplicationScheme, principal);

        await auditLogger.LogAsync(
            "OIDC_LOGIN_SUCCESS",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email, SessionId = session.Id },
            user.TenantId,
            user.Email,
            cancellationToken);

        return Redirect($"{clientBase}/overview");
    }
}
