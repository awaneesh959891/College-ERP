using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Identity.Services;

public static class IdentityHelpers
{
    public const string SessionIdClaim = "sid";
    public const string PermissionClaim = "perm";
    public const string TenantIdClaim = "tenant_id";
    public const string TenantSlugClaim = "tenant_slug";

    public static string GenerateSecureToken(int numBytes = 32)
    {
        var bytes = RandomNumberGenerator.GetBytes(numBytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string GetIpAddress(HttpContext? context)
    {
        if (context is null)
        {
            return "unknown";
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    public static string GetUserAgent(HttpContext? context)
    {
        var ua = context?.Request.Headers.UserAgent.ToString();
        if (string.IsNullOrWhiteSpace(ua))
        {
            return "Unknown";
        }

        return ua.Length > 500 ? ua[..500] : ua;
    }

    public static string DeriveDeviceName(string userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent) || userAgent == "Unknown")
        {
            return "Unknown Device";
        }

        var browser = userAgent.Contains("Edg/", StringComparison.OrdinalIgnoreCase) ? "Edge"
            : userAgent.Contains("Chrome/", StringComparison.OrdinalIgnoreCase) ? "Chrome"
            : userAgent.Contains("Firefox/", StringComparison.OrdinalIgnoreCase) ? "Firefox"
            : userAgent.Contains("Safari/", StringComparison.OrdinalIgnoreCase) ? "Safari"
            : "Browser";

        var os = userAgent.Contains("Windows", StringComparison.OrdinalIgnoreCase) ? "Windows"
            : userAgent.Contains("Mac OS", StringComparison.OrdinalIgnoreCase) ? "macOS"
            : userAgent.Contains("Linux", StringComparison.OrdinalIgnoreCase) ? "Linux"
            : userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase) ? "Android"
            : userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase) || userAgent.Contains("iPad", StringComparison.OrdinalIgnoreCase) ? "iOS"
            : "Device";

        return $"{browser} on {os}";
    }

    public static async Task<(IReadOnlyCollection<string> Roles, IReadOnlyCollection<string> Permissions)>
        GetUserRolesAndPermissionsAsync(
            CollegeErpDbContext dbContext,
            Guid userId,
            CancellationToken cancellationToken)
    {
        var roleRecords = await (
            from ur in dbContext.UserRoles
            join r in dbContext.Roles on ur.RoleId equals r.Id
            where ur.UserId == userId
            select new { r.Id, r.Name }
        ).ToListAsync(cancellationToken);

        var roleIds = roleRecords.Select(r => r.Id).ToList();
        var roles = roleRecords
            .Where(r => !string.IsNullOrWhiteSpace(r.Name))
            .Select(r => r.Name!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(r => r, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (roleIds.Count == 0)
        {
            return (roles, []);
        }

        var permissions = await (
            from rp in dbContext.RolePermissions
            join p in dbContext.Permissions on rp.PermissionId equals p.Id
            where roleIds.Contains(rp.RoleId)
            select p.Code
        ).Distinct().OrderBy(c => c).ToArrayAsync(cancellationToken);

        return (roles, permissions);
    }

    public static async Task<CurrentUserDto> BuildCurrentUserDtoAsync(
        CollegeErpDbContext dbContext,
        ApplicationUser user,
        Guid? activeSessionId,
        CancellationToken cancellationToken)
    {
        var (roles, permissions) = await GetUserRolesAndPermissionsAsync(dbContext, user.Id, cancellationToken);

        return new CurrentUserDto(
            Id: user.Id,
            TenantId: user.TenantId,
            Email: user.Email ?? string.Empty,
            FirstName: user.FirstName,
            LastName: user.LastName,
            DisplayName: user.DisplayName,
            PhoneNumber: user.PhoneNumber,
            JobTitle: user.JobTitle,
            TimeZone: user.TimeZone,
            Locale: user.Locale,
            EmailConfirmed: user.EmailConfirmed,
            MfaEnabled: user.TwoFactorEnabled,
            Roles: roles,
            Permissions: permissions,
            ActiveSessionId: activeSessionId);
    }

    public static async Task<ClaimsPrincipal> BuildPrincipalAsync(
        ApplicationUser user,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions,
        Guid sessionId,
        string? tenantSlug = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email ?? user.UserName ?? user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(SessionIdClaim, sessionId.ToString())
        };

        if (user.TenantId.HasValue)
        {
            claims.Add(new Claim(TenantIdClaim, user.TenantId.Value.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(tenantSlug))
        {
            claims.Add(new Claim(TenantSlugClaim, tenantSlug.Trim().ToLowerInvariant()));
        }

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var permission in permissions)
        {
            claims.Add(new Claim(PermissionClaim, permission));
        }

        var identity = new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme);
        return await Task.FromResult(new ClaimsPrincipal(identity));
    }

    public static async Task<bool> IsPasswordReusedAsync(
        CollegeErpDbContext dbContext,
        IPasswordHasher<ApplicationUser> passwordHasher,
        ApplicationUser user,
        string candidatePassword,
        int historyLimit,
        CancellationToken cancellationToken)
    {
        var recentHashes = await dbContext.PasswordHistory
            .AsNoTracking()
            .Where(p => p.UserId == user.Id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Take(Math.Max(1, historyLimit))
            .Select(p => p.PasswordHash)
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(user.PasswordHash) && !recentHashes.Contains(user.PasswordHash))
        {
            recentHashes.Insert(0, user.PasswordHash);
        }

        foreach (var hash in recentHashes)
        {
            var verify = passwordHasher.VerifyHashedPassword(user, hash, candidatePassword);
            if (verify is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded)
            {
                return true;
            }
        }

        return false;
    }

    public static async Task RecordPasswordHistoryAsync(
        CollegeErpDbContext dbContext,
        Guid userId,
        string? passwordHash,
        DateTimeOffset now,
        int historyLimit,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return;
        }

        dbContext.PasswordHistory.Add(PasswordHistoryEntry.Create(userId, passwordHash, now));

        var excess = await dbContext.PasswordHistory
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Skip(Math.Max(1, historyLimit))
            .ToListAsync(cancellationToken);

        if (excess.Count > 0)
        {
            dbContext.PasswordHistory.RemoveRange(excess);
        }
    }

    public static string FormatAuthenticatorKey(string unformattedKey)
    {
        var result = new StringBuilder();
        var currentPosition = 0;
        while (currentPosition + 4 < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
            currentPosition += 4;
        }

        if (currentPosition < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition));
        }

        return result.ToString().ToLowerInvariant();
    }

    public static string GenerateTotpUri(UrlEncoder urlEncoder, string email, string unformattedKey) =>
        string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6",
            urlEncoder.Encode("CollegeERP"),
            urlEncoder.Encode(email),
            unformattedKey);
}
