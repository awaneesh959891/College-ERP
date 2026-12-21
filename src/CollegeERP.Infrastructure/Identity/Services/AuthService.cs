using System.Net;
using System.Security.Claims;
using System.Text;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class AuthService(
    CollegeErpDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IPasswordHasher<ApplicationUser> passwordHasher,
    ICurrentUserService currentUserService,
    ITenantExecutionScope tenantExecutionScope,
    IDateTimeProvider dateTimeProvider,
    IEmailSenderService emailSender,
    ISecurityAuditLogger auditLogger,
    IHttpContextAccessor httpContextAccessor,
    IOptions<SecurityOptions> securityOptions,
    IOptions<OidcOptions> oidcOptions) : IAuthService
{
    public async Task<BootstrapStatusDto> GetBootstrapStatusAsync(CancellationToken cancellationToken = default)
    {
        var hasUsers = await dbContext.Users.IgnoreQueryFilters().AnyAsync(cancellationToken);
        return new BootstrapStatusDto(!hasUsers);
    }

    public async Task<CurrentUserDto> BootstrapSuperAdminAsync(
        BootstrapAdminRequest request,
        CancellationToken cancellationToken = default)
    {
        using var _ = tenantExecutionScope.BeginPlatformScope();

        var hasUsers = await dbContext.Users.IgnoreQueryFilters().AnyAsync(cancellationToken);
        if (hasUsers)
        {
            throw new ConflictException("Initial administrator setup has already been completed.");
        }

        var now = dateTimeProvider.UtcNow;
        var email = request.Email.Trim().ToLowerInvariant();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            TenantId = null,
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            JobTitle = "Platform Super Administrator",
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = now,
            PasswordChangedAtUtc = now
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        EnsureIdentitySucceeded(createResult);

        var roleResult = await userManager.AddToRoleAsync(user, SystemRoles.PlatformSuperAdmin);
        EnsureIdentitySucceeded(roleResult);

        await IdentityHelpers.RecordPasswordHistoryAsync(
            dbContext,
            user.Id,
            user.PasswordHash,
            now,
            securityOptions.Value.PasswordHistoryLimit,
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "BOOTSTRAP_SUPER_ADMIN",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email },
            tenantId: null,
            actorOverride: user.Email,
            cancellationToken: cancellationToken);

        return await SignInUserWithSessionAsync(user, rememberMe: true, "Bootstrap", cancellationToken);
    }

    public async Task<LoginResultDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        using var _ = tenantExecutionScope.BeginPlatformScope();

        var now = dateTimeProvider.UtcNow;
        var email = request.Email.Trim().ToLowerInvariant();
        var httpContext = httpContextAccessor.HttpContext;
        var ipAddress = IdentityHelpers.GetIpAddress(httpContext);
        var userAgent = IdentityHelpers.GetUserAgent(httpContext);
        var correlationId = httpContext?.Items["CorrelationId"]?.ToString();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null || user.IsDeleted || !user.IsActive)
        {
            await RecordLoginAttemptAsync(null, null, email, false, "Invalid credentials", ipAddress, userAgent, false, null, correlationId, now, cancellationToken);
            throw new AuthenticationFailedException("Invalid email or password.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            await RecordLoginAttemptAsync(user.Id, user.TenantId, email, false, "Account locked out", ipAddress, userAgent, true, "Attempted login on locked account", correlationId, now, cancellationToken);
            return new LoginResultDto(
                Succeeded: false,
                RequiresMfa: false,
                IsLockedOut: true,
                RequiresEmailConfirmation: false,
                User: null,
                LockoutEndUtc: user.LockoutEnd,
                Message: "Account is temporarily locked due to multiple failed sign-in attempts.");
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            var isNowLocked = await userManager.IsLockedOutAsync(user);
            var (suspicious, suspiciousReason) = await EvaluateSuspiciousPatternAsync(user, ipAddress, userAgent, false, now, cancellationToken);

            await RecordLoginAttemptAsync(
                user.Id,
                user.TenantId,
                email,
                succeeded: false,
                failureReason: isNowLocked ? "Invalid password (account locked)" : "Invalid password",
                ipAddress,
                userAgent,
                suspicious || isNowLocked,
                suspiciousReason ?? (isNowLocked ? "Lockout threshold reached" : null),
                correlationId,
                now,
                cancellationToken);

            if (isNowLocked)
            {
                await auditLogger.LogAsync("ACCOUNT_LOCKED", nameof(ApplicationUser), user.Id.ToString(), new { user.Email, ipAddress }, user.TenantId, user.Email, cancellationToken);
                return new LoginResultDto(
                    Succeeded: false,
                    RequiresMfa: false,
                    IsLockedOut: true,
                    RequiresEmailConfirmation: false,
                    User: null,
                    LockoutEndUtc: user.LockoutEnd,
                    Message: "Too many failed attempts. Your account has been temporarily locked.");
            }

            throw new AuthenticationFailedException("Invalid email or password.");
        }

        if (securityOptions.Value.RequireConfirmedEmail && !user.EmailConfirmed)
        {
            await RecordLoginAttemptAsync(user.Id, user.TenantId, email, false, "Email not verified", ipAddress, userAgent, false, null, correlationId, now, cancellationToken);
            return new LoginResultDto(
                Succeeded: false,
                RequiresMfa: false,
                IsLockedOut: false,
                RequiresEmailConfirmation: true,
                User: null,
                LockoutEndUtc: null,
                Message: "Verify your email address before signing in.");
        }

        await EnsureUserTenantCanSignInAsync(user, email, ipAddress, userAgent, correlationId, now, cancellationToken);

        await userManager.ResetAccessFailedCountAsync(user);

        var (isSuspicious, reason) = await EvaluateSuspiciousPatternAsync(user, ipAddress, userAgent, true, now, cancellationToken);

        if (user.TwoFactorEnabled)
        {
            await SignInTwoFactorChallengeCookieAsync(user, request.RememberMe);
            await RecordLoginAttemptAsync(user.Id, user.TenantId, email, false, "MFA verification pending", ipAddress, userAgent, isSuspicious, reason, correlationId, now, cancellationToken);

            return new LoginResultDto(
                Succeeded: false,
                RequiresMfa: true,
                IsLockedOut: false,
                RequiresEmailConfirmation: false,
                User: null,
                LockoutEndUtc: null,
                Message: "Multi-factor authentication verification required.");
        }

        await RecordLoginAttemptAsync(user.Id, user.TenantId, email, true, null, ipAddress, userAgent, isSuspicious, reason, correlationId, now, cancellationToken);
        var currentUser = await SignInUserWithSessionAsync(user, request.RememberMe, isSuspicious ? $"Password ({reason})" : "Password", cancellationToken);

        return new LoginResultDto(
            Succeeded: true,
            RequiresMfa: false,
            IsLockedOut: false,
            RequiresEmailConfirmation: false,
            User: currentUser,
            LockoutEndUtc: null,
            Message: null);
    }

    public async Task<LoginResultDto> VerifyMfaAsync(MfaVerifyRequest request, CancellationToken cancellationToken = default)
    {
        using var _ = tenantExecutionScope.BeginPlatformScope();

        var httpContext = httpContextAccessor.HttpContext
            ?? throw new AuthenticationFailedException("HTTP context is unavailable.");

        var twoFactorAuth = await httpContext.AuthenticateAsync(IdentityConstants.TwoFactorUserIdScheme);
        if (!twoFactorAuth.Succeeded || twoFactorAuth.Principal is null)
        {
            throw new AuthenticationFailedException("Your MFA verification session has expired. Please sign in again.", "mfa_session_expired");
        }

        var userIdRaw = twoFactorAuth.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new AuthenticationFailedException("Invalid MFA verification context.");
        }

        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new AuthenticationFailedException("User account could not be found.");

        if (!user.IsActive || user.IsDeleted || await userManager.IsLockedOutAsync(user))
        {
            throw new AuthenticationFailedException("Account is unavailable or locked.");
        }

        var normalizedCode = request.Code.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        bool verified;
        if (request.UseRecoveryCode)
        {
            var redeem = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, normalizedCode);
            verified = redeem.Succeeded;
        }
        else
        {
            verified = await userManager.VerifyTwoFactorTokenAsync(
                user,
                userManager.Options.Tokens.AuthenticatorTokenProvider,
                normalizedCode);
        }

        var now = dateTimeProvider.UtcNow;
        var ipAddress = IdentityHelpers.GetIpAddress(httpContext);
        var userAgent = IdentityHelpers.GetUserAgent(httpContext);
        var correlationId = httpContext.Items["CorrelationId"]?.ToString();

        if (!verified)
        {
            await userManager.AccessFailedAsync(user);
            await RecordLoginAttemptAsync(user.Id, user.TenantId, user.Email ?? string.Empty, false, "Invalid MFA code", ipAddress, userAgent, true, "Invalid MFA challenge response", correlationId, now, cancellationToken);
            throw new AuthenticationFailedException("Invalid authenticator or recovery code.", "invalid_mfa_code");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        await httpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);

        var rememberMe = string.Equals(twoFactorAuth.Principal.FindFirstValue("remember_me"), "true", StringComparison.OrdinalIgnoreCase);
        await RecordLoginAttemptAsync(user.Id, user.TenantId, user.Email ?? string.Empty, true, null, ipAddress, userAgent, false, null, correlationId, now, cancellationToken);

        var currentUser = await SignInUserWithSessionAsync(user, rememberMe, request.UseRecoveryCode ? "MFA Recovery Code" : "MFA TOTP", cancellationToken);

        return new LoginResultDto(
            Succeeded: true,
            RequiresMfa: false,
            IsLockedOut: false,
            RequiresEmailConfirmation: false,
            User: currentUser,
            LockoutEndUtc: null,
            Message: null);
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return;
        }

        var sessionClaim = httpContext.User.FindFirstValue(IdentityHelpers.SessionIdClaim);
        if (Guid.TryParse(sessionClaim, out var sessionId))
        {
            var session = await dbContext.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
            if (session is not null)
            {
                session.Revoke(dateTimeProvider.UtcNow, "User signed out");
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        if (currentUserService.IsAuthenticated)
        {
            await auditLogger.LogAsync(
                "LOGOUT",
                nameof(ApplicationUser),
                currentUserService.UserId ?? "unknown",
                null,
                cancellationToken: cancellationToken);
        }

        await httpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        await httpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
    }

    public async Task<CurrentUserDto?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUserService.IsAuthenticated || !Guid.TryParse(currentUserService.UserId, out var userId))
        {
            return null;
        }

        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var sessionClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(IdentityHelpers.SessionIdClaim);
        Guid? activeSessionId = Guid.TryParse(sessionClaim, out var sid) ? sid : null;

        return await IdentityHelpers.BuildCurrentUserDtoAsync(dbContext, user, activeSessionId, cancellationToken);
    }

    public async Task AcceptInvitationAsync(AcceptInvitationRequest request, CancellationToken cancellationToken = default)
    {
        using var _ = tenantExecutionScope.BeginPlatformScope();

        var now = dateTimeProvider.UtcNow;
        var tokenHash = IdentityHelpers.HashToken(request.Token.Trim());

        var invitation = await dbContext.UserInvitations
            .FirstOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken)
            ?? throw new NotFoundException("Invitation", "token");

        if (!invitation.IsPending(now))
        {
            throw new ConflictException("This invitation has expired, been revoked, or was already accepted.");
        }

        var existingUser = await userManager.FindByEmailAsync(invitation.Email);
        if (existingUser is not null)
        {
            throw new ConflictException("An account with this email address already exists.");
        }

        var role = await dbContext.Roles.FirstOrDefaultAsync(r => r.Id == invitation.RoleId, cancellationToken)
            ?? throw new NotFoundException("Role", invitation.RoleId);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            TenantId = invitation.TenantId,
            UserName = invitation.Email,
            Email = invitation.Email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = now,
            PasswordChangedAtUtc = now
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        EnsureIdentitySucceeded(createResult);

        dbContext.UserRoles.Add(new IdentityUserRole<Guid>
        {
            UserId = user.Id,
            RoleId = role.Id
        });

        invitation.MarkAccepted(now);
        await IdentityHelpers.RecordPasswordHistoryAsync(
            dbContext,
            user.Id,
            user.PasswordHash,
            now,
            securityOptions.Value.PasswordHistoryLimit,
            cancellationToken);

        if (user.TenantId.HasValue)
        {
            var unlinkedStudents = await dbContext.Students
                .Where(s => s.TenantId == user.TenantId.Value && s.Email == user.Email && s.UserId == null)
                .ToListAsync(cancellationToken);
            foreach (var student in unlinkedStudents)
            {
                student.LinkUser(user.Id);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "INVITATION_ACCEPTED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email, Role = role.Name },
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default)
    {
        using var _ = tenantExecutionScope.BeginPlatformScope();

        var user = await userManager.FindByIdAsync(request.UserId.ToString())
            ?? throw new NotFoundException("User", request.UserId);

        if (user.EmailConfirmed)
        {
            return;
        }

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        }
        catch
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["token"] = ["Invalid or malformed verification token."]
            });
        }

        var result = await userManager.ConfirmEmailAsync(user, decodedToken);
        EnsureIdentitySucceeded(result);

        await auditLogger.LogAsync(
            "EMAIL_VERIFIED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email },
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public async Task ResendVerificationAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || user.IsDeleted || user.EmailConfirmed)
        {
            return;
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = $"{securityOptions.Value.ClientAppBaseUrl.TrimEnd('/')}/auth/verify-email?userId={user.Id}&token={Uri.EscapeDataString(encodedToken)}";

        await emailSender.SendEmailAsync(
            user.Email!,
            "Verify your CollegeERP email address",
            $"<p>Hello {WebUtility.HtmlEncode(user.FirstName)},</p><p>Verify your email by opening <a href=\"{link}\">this verification link</a>.</p>",
            $"Hello {user.FirstName}, verify your CollegeERP email: {link}",
            cancellationToken);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        using var _ = tenantExecutionScope.BeginPlatformScope();

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || user.IsDeleted || !user.IsActive)
        {
            // Enumeration-safe: return silently.
            return;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = $"{securityOptions.Value.ClientAppBaseUrl.TrimEnd('/')}/auth/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(encodedToken)}";

        await emailSender.SendEmailAsync(
            user.Email!,
            "Reset your CollegeERP password",
            $"<p>Hello {WebUtility.HtmlEncode(user.FirstName)},</p><p>Reset your password via <a href=\"{link}\">this link</a>.</p>",
            $"Reset your CollegeERP password: {link}",
            cancellationToken);

        await auditLogger.LogAsync(
            "PASSWORD_RESET_REQUESTED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email },
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        using var _ = tenantExecutionScope.BeginPlatformScope();

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email)
            ?? throw new ValidationException(new Dictionary<string, string[]>
            {
                ["token"] = ["Invalid or expired password reset token."]
            });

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

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        }
        catch
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["token"] = ["Invalid or malformed password reset token."]
            });
        }

        var resetResult = await userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
        EnsureIdentitySucceeded(resetResult);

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

        // Revoke all active sessions after password reset
        var activeSessions = await dbContext.UserSessions
            .Where(s => s.UserId == user.Id && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.Revoke(now, "Password reset");
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "PASSWORD_RESET_COMPLETED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email, RevokedSessions = activeSessions.Count },
            user.TenantId,
            user.Email,
            cancellationToken);
    }

    public IReadOnlyCollection<ExternalProviderDto> GetExternalProviders() =>
        oidcOptions.Value.Providers
            .Where(p => p.Enabled && !string.IsNullOrWhiteSpace(p.Scheme))
            .Select(p => new ExternalProviderDto(p.Scheme, string.IsNullOrWhiteSpace(p.DisplayName) ? p.Scheme : p.DisplayName))
            .ToArray();

    private async Task<CurrentUserDto> SignInUserWithSessionAsync(
        ApplicationUser user,
        bool rememberMe,
        string authMethod,
        CancellationToken cancellationToken)
    {
        var httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("HTTP context is required to establish an authentication session.");

        var now = dateTimeProvider.UtcNow;
        var opts = securityOptions.Value;
        var expiresAt = rememberMe
            ? now.AddDays(Math.Max(1, opts.RememberMeSessionLifetimeDays))
            : now.AddHours(Math.Max(1, opts.SessionLifetimeHours));

        var userAgent = IdentityHelpers.GetUserAgent(httpContext);
        var ipAddress = IdentityHelpers.GetIpAddress(httpContext);
        var rawSessionToken = IdentityHelpers.GenerateSecureToken();

        var session = UserSession.Create(
            user.Id,
            user.TenantId,
            IdentityHelpers.HashToken(rawSessionToken),
            IdentityHelpers.DeriveDeviceName(userAgent),
            userAgent,
            ipAddress,
            now,
            expiresAt);

        dbContext.UserSessions.Add(session);

        user.LastLoginAtUtc = now;
        user.LastLoginIp = ipAddress;
        await dbContext.SaveChangesAsync(cancellationToken);

        string? tenantSlug = null;
        if (user.TenantId.HasValue)
        {
            tenantSlug = await dbContext.Colleges
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(c => c.Id == user.TenantId.Value && !c.IsDeleted)
                .Select(c => c.Slug)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var (roles, permissions) = await IdentityHelpers.GetUserRolesAndPermissionsAsync(dbContext, user.Id, cancellationToken);
        var principal = await IdentityHelpers.BuildPrincipalAsync(user, roles, permissions, session.Id, tenantSlug);

        await httpContext.SignInAsync(
            IdentityConstants.ApplicationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = expiresAt,
                IssuedUtc = now
            });

        await auditLogger.LogAsync(
            "LOGIN_SUCCESS",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email, Method = authMethod, SessionId = session.Id, ipAddress },
            user.TenantId,
            user.Email,
            cancellationToken);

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
            ActiveSessionId: session.Id);
    }

    private async Task SignInTwoFactorChallengeCookieAsync(ApplicationUser user, bool rememberMe)
    {
        var httpContext = httpContextAccessor.HttpContext!;
        var identity = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
        identity.AddClaim(new Claim("remember_me", rememberMe ? "true" : "false"));

        await httpContext.SignInAsync(
            IdentityConstants.TwoFactorUserIdScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                ExpiresUtc = dateTimeProvider.UtcNow.AddMinutes(10)
            });
    }

    private async Task<(bool IsSuspicious, string? Reason)> EvaluateSuspiciousPatternAsync(
        ApplicationUser user,
        string ipAddress,
        string userAgent,
        bool isSuccessAttempt,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var recentFailures = await dbContext.LoginHistory
            .AsNoTracking()
            .CountAsync(
                h => h.UserId == user.Id && !h.Succeeded && h.OccurredAtUtc >= now.AddMinutes(-15),
                cancellationToken);

        if (recentFailures >= securityOptions.Value.SuspiciousFailureThreshold)
        {
            return (true, $"Preceded by {recentFailures} failed attempts within 15 minutes");
        }

        if (!isSuccessAttempt)
        {
            return (false, null);
        }

        var hadPriorLogins = await dbContext.LoginHistory
            .AsNoTracking()
            .AnyAsync(h => h.UserId == user.Id && h.Succeeded, cancellationToken);

        if (!hadPriorLogins)
        {
            return (false, null);
        }

        var knownIp = await dbContext.LoginHistory
            .AsNoTracking()
            .AnyAsync(h => h.UserId == user.Id && h.Succeeded && h.IpAddress == ipAddress, cancellationToken);

        if (!knownIp)
        {
            return (true, "Sign-in from previously unseen IP address");
        }

        var knownDevice = await dbContext.LoginHistory
            .AsNoTracking()
            .AnyAsync(h => h.UserId == user.Id && h.Succeeded && h.UserAgent == userAgent, cancellationToken);

        if (!knownDevice)
        {
            return (true, "Sign-in from previously unseen browser or device");
        }

        return (false, null);
    }

    private async Task RecordLoginAttemptAsync(
        Guid? userId,
        Guid? tenantId,
        string email,
        bool succeeded,
        string? failureReason,
        string ipAddress,
        string userAgent,
        bool isSuspicious,
        string? suspiciousReason,
        string? correlationId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        dbContext.LoginHistory.Add(LoginHistoryEntry.Create(
            userId,
            tenantId,
            email,
            succeeded,
            failureReason,
            ipAddress,
            userAgent,
            isSuspicious,
            suspiciousReason,
            correlationId,
            now));

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureUserTenantCanSignInAsync(
        ApplicationUser user,
        string email,
        string ipAddress,
        string userAgent,
        string? correlationId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!user.TenantId.HasValue)
        {
            return;
        }

        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == user.TenantId.Value && !c.IsDeleted, cancellationToken);

        if (college is null)
        {
            await RecordLoginAttemptAsync(user.Id, user.TenantId, email, false, "College tenant not found", ipAddress, userAgent, true, "Orphaned tenant login", correlationId, now, cancellationToken);
            throw new AuthenticationFailedException("Assigned college tenant is unavailable.");
        }

        if (college.Status is CollegeStatus.Suspended or CollegeStatus.Inactive or CollegeStatus.PendingApproval or CollegeStatus.Rejected)
        {
            var reason = $"College status is {college.Status}";
            await RecordLoginAttemptAsync(user.Id, user.TenantId, email, false, reason, ipAddress, userAgent, false, null, correlationId, now, cancellationToken);
            throw new ForbiddenAccessException(
                college.Status == CollegeStatus.Suspended
                    ? $"This college tenant is currently suspended{(string.IsNullOrWhiteSpace(college.SuspensionReason) ? "." : $": {college.SuspensionReason}")}"
                    : $"This college tenant is currently {college.Status} and cannot accept user sign-ins.");
        }
    }

    private static void EnsureIdentitySucceeded(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["identity"] = result.Errors.Select(e => e.Description).ToArray()
        };
        throw new ValidationException(errors);
    }
}
