using System.Net;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class UserManagementService(
    CollegeErpDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ICurrentTenantService currentTenantService,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    IEmailSenderService emailSender,
    ISecurityAuditLogger auditLogger,
    ITenantUsageLimitService tenantUsageLimitService,
    IOptions<SecurityOptions> securityOptions) : IUserManagementService
{
    public async Task<PagedResponse<UserListItemDto>> GetUsersAsync(
        UserFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;
        var query = BuildTenantScopedUsersQuery();

        if (request.IsActive.HasValue)
        {
            query = query.Where(u => u.IsActive == request.IsActive.Value);
        }

        if (request.IsLockedOut.HasValue)
        {
            query = request.IsLockedOut.Value
                ? query.Where(u => u.LockoutEnabled && u.LockoutEnd != null && u.LockoutEnd > now)
                : query.Where(u => !u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= now);
        }

        if (request.RoleId.HasValue)
        {
            var roleUserIds = dbContext.UserRoles
                .Where(ur => ur.RoleId == request.RoleId.Value)
                .Select(ur => ur.UserId);
            query = query.Where(u => roleUserIds.Contains(u.Id));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(u =>
                (u.Email != null && u.Email.Contains(term)) ||
                u.FirstName.Contains(term) ||
                u.LastName.Contains(term) ||
                (u.JobTitle != null && u.JobTitle.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var descending = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() switch
        {
            "email" => descending ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
            "lastname" => descending ? query.OrderByDescending(u => u.LastName) : query.OrderBy(u => u.LastName),
            "createdatutc" => descending ? query.OrderByDescending(u => u.CreatedAtUtc) : query.OrderBy(u => u.CreatedAtUtc),
            _ => descending ? query.OrderByDescending(u => u.FirstName).ThenByDescending(u => u.LastName) : query.OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
        };

        var users = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var userIds = users.Select(u => u.Id).ToList();
        var userRoles = await (
            from ur in dbContext.UserRoles
            join r in dbContext.Roles on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId)
            select new { ur.UserId, RoleName = r.Name ?? string.Empty }
        ).ToListAsync(cancellationToken);

        var roleLookup = userRoles
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyCollection<string>)g.Select(x => x.RoleName).OrderBy(n => n).ToArray());

        var items = users.Select(u => new UserListItemDto(
            u.Id,
            u.TenantId,
            u.Email ?? string.Empty,
            u.FirstName,
            u.LastName,
            u.DisplayName,
            u.JobTitle,
            u.IsActive,
            u.EmailConfirmed,
            u.TwoFactorEnabled,
            u.LockoutEnabled && u.LockoutEnd.HasValue && u.LockoutEnd.Value > now,
            u.LockoutEnd,
            u.LastLoginAtUtc,
            roleLookup.GetValueOrDefault(u.Id, []),
            u.CreatedAtUtc)).ToList();

        return new PagedResponse<UserListItemDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<UserDetailDto> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await FindTenantScopedUserAsync(userId, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        var roles = await (
            from ur in dbContext.UserRoles
            join r in dbContext.Roles on ur.RoleId equals r.Id
            where ur.UserId == user.Id
            orderby r.Name
            select new { r.Id, Name = r.Name ?? string.Empty }
        ).ToListAsync(cancellationToken);

        var activeSessionCount = await dbContext.UserSessions
            .CountAsync(s => s.UserId == user.Id && s.RevokedAtUtc == null && s.ExpiresAtUtc > now, cancellationToken);

        return new UserDetailDto(
            user.Id,
            user.TenantId,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.JobTitle,
            user.TimeZone,
            user.Locale,
            user.IsActive,
            user.EmailConfirmed,
            user.TwoFactorEnabled,
            user.LockoutEnabled && user.LockoutEnd.HasValue && user.LockoutEnd.Value > now,
            user.LockoutEnd,
            user.AccessFailedCount,
            user.LastLoginAtUtc,
            user.LastLoginIp,
            roles.Select(r => r.Id).ToArray(),
            roles.Select(r => r.Name).ToArray(),
            activeSessionCount,
            user.CreatedAtUtc);
    }

    public async Task<InvitationDto> InviteUserAsync(
        InviteUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant(), cancellationToken))
        {
            throw new ConflictException($"A user account with email '{email}' already exists.");
        }

        var role = await dbContext.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId, cancellationToken)
            ?? throw new NotFoundException("Role", request.RoleId);

        if (!currentTenantService.IsPlatformScope &&
            (role.Scope == RoleScope.Platform || (role.TenantId.HasValue && role.TenantId != currentTenantService.TenantId)))
        {
            throw new ForbiddenAccessException("You cannot invite users into a platform or foreign-tenant role.");
        }

        var now = dateTimeProvider.UtcNow;
        var existingPending = await dbContext.UserInvitations
            .Where(i => i.Email == email && i.AcceptedAtUtc == null && i.RevokedAtUtc == null && i.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);

        foreach (var prior in existingPending)
        {
            prior.Revoke(now);
        }

        var rawToken = IdentityHelpers.GenerateSecureToken();
        var inviterId = Guid.TryParse(currentUserService.UserId, out var parsed) ? parsed : Guid.Empty;
        var tenantId = role.Scope == RoleScope.Platform ? null : currentTenantService.TenantId;
        if (tenantId.HasValue)
        {
            await tenantUsageLimitService.EnsureWithinLimitAsync(tenantId.Value, UsageResourceType.Users, 1, cancellationToken);
        }

        var expiresAt = now.AddHours(Math.Max(1, securityOptions.Value.InvitationExpiryHours));

        var invitation = UserInvitation.Create(
            tenantId,
            email,
            request.FirstName,
            request.LastName,
            role.Id,
            IdentityHelpers.HashToken(rawToken),
            expiresAt,
            inviterId,
            now);

        dbContext.UserInvitations.Add(invitation);
        await dbContext.SaveChangesAsync(cancellationToken);

        var inviteUrl = $"{securityOptions.Value.ClientAppBaseUrl.TrimEnd('/')}/auth/accept-invitation?token={Uri.EscapeDataString(rawToken)}";
        await emailSender.SendEmailAsync(
            email,
            "You are invited to CollegeERP",
            $"<p>Hello {WebUtility.HtmlEncode(invitation.FirstName)},</p><p>You have been invited with the role <strong>{WebUtility.HtmlEncode(role.Name!)}</strong>. Accept your invitation here: <a href=\"{inviteUrl}\">{inviteUrl}</a></p>",
            $"Hello {invitation.FirstName}, accept your CollegeERP invitation ({role.Name}): {inviteUrl}",
            cancellationToken);

        await auditLogger.LogAsync(
            "USER_INVITED",
            nameof(UserInvitation),
            invitation.Id.ToString(),
            new { email, Role = role.Name, tenantId },
            tenantId,
            cancellationToken: cancellationToken);

        return new InvitationDto(
            invitation.Id,
            invitation.TenantId,
            invitation.Email,
            invitation.FirstName,
            invitation.LastName,
            invitation.RoleId,
            role.Name ?? string.Empty,
            "Pending",
            invitation.ExpiresAtUtc,
            invitation.AcceptedAtUtc,
            invitation.CreatedAtUtc);
    }

    public async Task<PagedResponse<InvitationDto>> GetInvitationsAsync(
        PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;
        var query = dbContext.UserInvitations.AsNoTracking();

        if (!currentTenantService.IsPlatformScope)
        {
            query = query.Where(i => i.TenantId == currentTenantService.TenantId);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(i =>
                i.Email.Contains(term) ||
                i.FirstName.Contains(term) ||
                i.LastName.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);

        var rows = await (
            from i in query
            join r in dbContext.Roles on i.RoleId equals r.Id into roleJoin
            from role in roleJoin.DefaultIfEmpty()
            orderby i.CreatedAtUtc descending
            select new
            {
                Invitation = i,
                RoleName = role != null ? role.Name : "Unknown"
            })
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(x =>
        {
            var inv = x.Invitation;
            var status = inv.AcceptedAtUtc is not null ? "Accepted"
                : inv.RevokedAtUtc is not null ? "Revoked"
                : inv.ExpiresAtUtc <= now ? "Expired"
                : "Pending";

            return new InvitationDto(
                inv.Id,
                inv.TenantId,
                inv.Email,
                inv.FirstName,
                inv.LastName,
                inv.RoleId,
                x.RoleName ?? "Unknown",
                status,
                inv.ExpiresAtUtc,
                inv.AcceptedAtUtc,
                inv.CreatedAtUtc);
        }).ToList();

        return new PagedResponse<InvitationDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task RevokeInvitationAsync(Guid invitationId, CancellationToken cancellationToken = default)
    {
        var invitation = await dbContext.UserInvitations.FirstOrDefaultAsync(i => i.Id == invitationId, cancellationToken)
            ?? throw new NotFoundException("Invitation", invitationId);

        if (!currentTenantService.IsPlatformScope && invitation.TenantId != currentTenantService.TenantId)
        {
            throw new TenantIsolationException();
        }

        invitation.Revoke(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "INVITATION_REVOKED",
            nameof(UserInvitation),
            invitation.Id.ToString(),
            new { invitation.Email },
            invitation.TenantId,
            cancellationToken: cancellationToken);
    }

    public async Task<UserDetailDto> UpdateUserAsync(
        Guid userId,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await FindTenantScopedUserAsync(userId, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        user.JobTitle = string.IsNullOrWhiteSpace(request.JobTitle) ? null : request.JobTitle.Trim();
        user.IsActive = request.IsActive;
        user.UpdatedAtUtc = now;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["identity"] = result.Errors.Select(e => e.Description).ToArray()
            });
        }

        if (!request.IsActive)
        {
            await RevokeAllSessionsInternalAsync(user.Id, now, "Account deactivated", cancellationToken);
        }

        await auditLogger.LogAsync(
            "USER_UPDATED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email, user.IsActive },
            user.TenantId,
            cancellationToken: cancellationToken);

        return await GetUserByIdAsync(user.Id, cancellationToken);
    }

    public async Task<UserDetailDto> AssignRolesAsync(
        Guid userId,
        AssignUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await FindTenantScopedUserAsync(userId, cancellationToken);
        var roleIds = request.RoleIds.Distinct().ToList();

        var roles = await dbContext.Roles
            .Where(r => roleIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        if (roles.Count != roleIds.Count)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["roleIds"] = ["One or more selected roles do not exist."]
            });
        }

        if (!currentTenantService.IsPlatformScope &&
            roles.Any(r => r.Scope == RoleScope.Platform || (r.TenantId.HasValue && r.TenantId != currentTenantService.TenantId)))
        {
            throw new ForbiddenAccessException("Tenant administrators cannot assign platform or foreign-tenant roles.");
        }

        // Guard against removing Platform Super Admin from the last remaining Platform Super Admin
        var superAdminRole = await dbContext.Roles.FirstOrDefaultAsync(
            r => r.TenantId == null && r.NormalizedName == SystemRoles.PlatformSuperAdmin.ToUpperInvariant(),
            cancellationToken);

        if (superAdminRole is not null && !roleIds.Contains(superAdminRole.Id))
        {
            var isCurrentlySuperAdmin = await dbContext.UserRoles
                .AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == superAdminRole.Id, cancellationToken);

            if (isCurrentlySuperAdmin)
            {
                var otherSuperAdmins = await dbContext.UserRoles
                    .CountAsync(ur => ur.RoleId == superAdminRole.Id && ur.UserId != user.Id, cancellationToken);

                if (otherSuperAdmins == 0)
                {
                    throw new ConflictException("Cannot remove the last Platform Super Admin role assignment.");
                }
            }
        }

        var existingAssignments = await dbContext.UserRoles
            .Where(ur => ur.UserId == user.Id)
            .ToListAsync(cancellationToken);

        dbContext.UserRoles.RemoveRange(existingAssignments);

        foreach (var role in roles)
        {
            dbContext.UserRoles.Add(new IdentityUserRole<Guid>
            {
                UserId = user.Id,
                RoleId = role.Id
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "USER_ROLES_UPDATED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email, Roles = roles.Select(r => r.Name).ToArray() },
            user.TenantId,
            cancellationToken: cancellationToken);

        return await GetUserByIdAsync(user.Id, cancellationToken);
    }

    public async Task<UserDetailDto> SetLockoutAsync(
        Guid userId,
        LockUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await FindTenantScopedUserAsync(userId, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        if (request.Lock && string.Equals(currentUserService.UserId, user.Id.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("You cannot lock your own account.");
        }

        if (request.Lock)
        {
            var until = request.DurationMinutes is > 0
                ? now.AddMinutes(request.DurationMinutes.Value)
                : DateTimeOffset.UtcNow.AddYears(100);

            await userManager.SetLockoutEnabledAsync(user, true);
            await userManager.SetLockoutEndDateAsync(user, until);
            await RevokeAllSessionsInternalAsync(user.Id, now, request.Reason ?? "Account locked by administrator", cancellationToken);

            await auditLogger.LogAsync(
                "USER_LOCKED",
                nameof(ApplicationUser),
                user.Id.ToString(),
                new { user.Email, until, request.Reason },
                user.TenantId,
                cancellationToken: cancellationToken);
        }
        else
        {
            await userManager.SetLockoutEndDateAsync(user, null);
            await userManager.ResetAccessFailedCountAsync(user);

            await auditLogger.LogAsync(
                "USER_UNLOCKED",
                nameof(ApplicationUser),
                user.Id.ToString(),
                new { user.Email },
                user.TenantId,
                cancellationToken: cancellationToken);
        }

        return await GetUserByIdAsync(user.Id, cancellationToken);
    }

    public async Task RevokeUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await FindTenantScopedUserAsync(userId, cancellationToken);
        var count = await RevokeAllSessionsInternalAsync(user.Id, dateTimeProvider.UtcNow, "Revoked by administrator", cancellationToken);

        await auditLogger.LogAsync(
            "USER_SESSIONS_REVOKED",
            nameof(ApplicationUser),
            user.Id.ToString(),
            new { user.Email, RevokedCount = count },
            user.TenantId,
            cancellationToken: cancellationToken);
    }

    private IQueryable<ApplicationUser> BuildTenantScopedUsersQuery()
    {
        var query = dbContext.Users.AsNoTracking();
        if (!currentTenantService.IsPlatformScope)
        {
            query = query.Where(u => u.TenantId == currentTenantService.TenantId);
        }

        return query;
    }

    private async Task<ApplicationUser> FindTenantScopedUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (!currentTenantService.IsPlatformScope && user.TenantId != currentTenantService.TenantId)
        {
            throw new TenantIsolationException("You cannot access or modify users belonging to another tenant.");
        }

        return user;
    }

    private async Task<int> RevokeAllSessionsInternalAsync(
        Guid userId,
        DateTimeOffset now,
        string reason,
        CancellationToken cancellationToken)
    {
        var sessions = await dbContext.UserSessions
            .Where(s => s.UserId == userId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.Revoke(now, reason);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return sessions.Count;
    }
}
