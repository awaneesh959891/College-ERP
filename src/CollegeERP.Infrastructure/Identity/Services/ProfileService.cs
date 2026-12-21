using System.Security.Claims;
using System.Text.Encodings.Web;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class ProfileService(
    CollegeErpDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IPasswordHasher<ApplicationUser> passwordHasher,
    ICurrentUserService currentUserService,
    ITenantExecutionScope tenantExecutionScope,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    IHttpContextAccessor httpContextAccessor,
    UrlEncoder urlEncoder,
    IOptions<SecurityOptions> securityOptions) : IProfileService
{
    public async Task<CurrentUserDto> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        return await IdentityHelpers.BuildCurrentUserDtoAsync(dbContext, user, GetCurrentSessionId(), cancellationToken);
    }

    public async Task<CurrentUserDto> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        user.JobTitle = string.IsNullOrWhiteSpace(request.JobTitle) ? null : request.JobTitle.Trim();
        user.TimeZone = request.TimeZone.Trim();
        user.Locale = request.Locale.Trim();
        user.UpdatedAtUtc = dateTimeProvider.UtcNow;

        var result = await userManager.UpdateAsync(user);
        EnsureIdentitySucceeded(result);

        await auditLogger.LogAsync(
            "PROFILE_UPDATED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.FirstName, user.LastName, user.JobTitle },
            user.TenantId,
            user.Email,
            cancellationToken);

        return await IdentityHelpers.BuildCurrentUserDtoAsync(dbContext, user, GetCurrentSessionId(), cancellationToken);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        using var scope = user.TenantId.HasValue
            ? tenantExecutionScope.BeginTenantScope(user.TenantId.Value)
            : tenantExecutionScope.BeginPlatformScope();

        if (await IdentityHelpers.IsPasswordReusedAsync(
                dbContext,
                passwordHasher,
                user,
                request.NewPassword,
                securityOptions.Value.PasswordHistoryLimit,
                cancellationToken))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["newPassword"] = [$"You cannot reuse any of your last {securityOptions.Value.PasswordHistoryLimit} passwords."]
            });
        }

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        EnsureIdentitySucceeded(result);

        var now = dateTimeProvider.UtcNow;
        user.PasswordChangedAtUtc = now;
        user.UpdatedAtUtc = now;
        await userManager.UpdateAsync(user);

        await IdentityHelpers.RecordPasswordHistoryAsync(
            dbContext,
            user.Id,
            user.PasswordHash,
            now,
            securityOptions.Value.PasswordHistoryLimit,
            cancellationToken);

        var currentSessionId = GetCurrentSessionId();
        var otherSessions = await dbContext.UserSessions
            .Where(s => s.UserId == user.Id && s.RevokedAtUtc == null && (!currentSessionId.HasValue || s.Id != currentSessionId.Value))
            .ToListAsync(cancellationToken);

        foreach (var session in otherSessions)
        {
            session.Revoke(now, "Password changed");
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "PASSWORD_CHANGED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { RevokedOtherSessions = otherSessions.Count },
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public async Task<MfaSetupDto> GetMfaSetupAsync(bool resetKey = false, CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);

        if (resetKey)
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
        }

        var unformattedKey = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(unformattedKey))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            unformattedKey = await userManager.GetAuthenticatorKeyAsync(user)
                ?? throw new InvalidOperationException("Failed to generate authenticator key.");
        }

        return new MfaSetupDto(
            SharedKey: unformattedKey,
            FormattedKey: IdentityHelpers.FormatAuthenticatorKey(unformattedKey),
            AuthenticatorUri: IdentityHelpers.GenerateTotpUri(urlEncoder, user.Email ?? user.UserName!, unformattedKey),
            MfaEnabled: user.TwoFactorEnabled);
    }

    public async Task<MfaRecoveryCodesDto> EnableMfaAsync(
        EnableMfaRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        var code = request.VerificationCode.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        var valid = await userManager.VerifyTwoFactorTokenAsync(
            user,
            userManager.Options.Tokens.AuthenticatorTokenProvider,
            code);

        if (!valid)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["verificationCode"] = ["Verification code is invalid. Sync your authenticator app and try again."]
            });
        }

        await userManager.SetTwoFactorEnabledAsync(user, true);
        var recoveryCodes = (await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))?.ToArray() ?? [];

        await auditLogger.LogAsync(
            "MFA_ENABLED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            null,
            user.TenantId,
            user.Email,
            cancellationToken);

        return new MfaRecoveryCodesDto(recoveryCodes);
    }

    public async Task DisableMfaAsync(DisableMfaRequest request, CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);

        var validPassword = await userManager.CheckPasswordAsync(user, request.CurrentPassword);
        if (!validPassword)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["currentPassword"] = ["Current password is incorrect."]
            });
        }

        await userManager.SetTwoFactorEnabledAsync(user, false);
        await userManager.ResetAuthenticatorKeyAsync(user);

        await auditLogger.LogAsync(
            "MFA_DISABLED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            null,
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public async Task<MfaRecoveryCodesDto> RegenerateRecoveryCodesAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        if (!user.TwoFactorEnabled)
        {
            throw new ConflictException("Enable multi-factor authentication before generating recovery codes.");
        }

        var codes = (await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))?.ToArray() ?? [];

        await auditLogger.LogAsync(
            "MFA_RECOVERY_CODES_REGENERATED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            null,
            user.TenantId,
            user.Email,
            cancellationToken);

        return new MfaRecoveryCodesDto(codes);
    }

    public async Task<IReadOnlyCollection<UserSessionDto>> GetActiveSessionsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var currentSessionId = GetCurrentSessionId();

        var sessions = await dbContext.UserSessions
            .AsNoTracking()
            .Where(s => s.UserId == user.Id && s.RevokedAtUtc == null && s.ExpiresAtUtc > now)
            .OrderByDescending(s => s.LastActivityAtUtc)
            .Select(s => new UserSessionDto(
                s.Id,
                s.DeviceName,
                s.UserAgent,
                s.IpAddress,
                s.CreatedAtUtc,
                s.LastActivityAtUtc,
                s.ExpiresAtUtc,
                currentSessionId.HasValue && s.Id == currentSessionId.Value))
            .ToListAsync(cancellationToken);

        return sessions;
    }

    public async Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        using var scope = user.TenantId.HasValue
            ? tenantExecutionScope.BeginTenantScope(user.TenantId.Value)
            : tenantExecutionScope.BeginPlatformScope();

        var session = await dbContext.UserSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == user.Id, cancellationToken)
            ?? throw new NotFoundException("Session", sessionId);

        session.Revoke(dateTimeProvider.UtcNow, "Revoked by user");
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "SESSION_REVOKED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { SessionId = sessionId },
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public async Task RevokeOtherSessionsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        using var scope = user.TenantId.HasValue
            ? tenantExecutionScope.BeginTenantScope(user.TenantId.Value)
            : tenantExecutionScope.BeginPlatformScope();

        var currentSessionId = GetCurrentSessionId();
        var now = dateTimeProvider.UtcNow;

        var others = await dbContext.UserSessions
            .Where(s => s.UserId == user.Id && s.RevokedAtUtc == null && (!currentSessionId.HasValue || s.Id != currentSessionId.Value))
            .ToListAsync(cancellationToken);

        foreach (var session in others)
        {
            session.Revoke(now, "Revoked other devices by user");
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "OTHER_SESSIONS_REVOKED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { RevokedCount = others.Count },
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public async Task<PagedResponse<LoginHistoryDto>> GetMyLoginHistoryAsync(
        LoginHistoryFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthenticatedUserAsync(cancellationToken);
        var query = dbContext.LoginHistory.AsNoTracking().Where(h => h.UserId == user.Id);

        if (request.Succeeded.HasValue)
        {
            query = query.Where(h => h.Succeeded == request.Succeeded.Value);
        }

        if (request.SuspiciousOnly == true)
        {
            query = query.Where(h => h.IsSuspicious);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(h =>
                h.IpAddress.Contains(term) ||
                h.UserAgent.Contains(term) ||
                (h.FailureReason != null && h.FailureReason.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        query = descending ? query.OrderByDescending(h => h.OccurredAtUtc) : query.OrderBy(h => h.OccurredAtUtc);

        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(h => new LoginHistoryDto(
                h.Id,
                h.UserId,
                h.TenantId,
                h.Email,
                h.Succeeded,
                h.FailureReason,
                h.IpAddress,
                h.UserAgent,
                h.IsSuspicious,
                h.SuspiciousReason,
                h.CorrelationId,
                h.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResponse<LoginHistoryDto>(items, request.PageNumber, request.PageSize, total);
    }

    private async Task<ApplicationUser> GetAuthenticatedUserAsync(CancellationToken cancellationToken)
    {
        if (!currentUserService.IsAuthenticated || !Guid.TryParse(currentUserService.UserId, out var userId))
        {
            throw new AuthenticationFailedException("Authentication is required.");
        }

        return await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken)
            ?? throw new AuthenticationFailedException("Authenticated user account was not found.");
    }

    private Guid? GetCurrentSessionId()
    {
        var raw = httpContextAccessor.HttpContext?.User.FindFirstValue(IdentityHelpers.SessionIdClaim);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private static void EnsureIdentitySucceeded(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        throw new ValidationException(new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["identity"] = result.Errors.Select(e => e.Description).ToArray()
        });
    }
}
