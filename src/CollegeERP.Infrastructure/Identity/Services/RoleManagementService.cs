using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class RoleManagementService(
    CollegeErpDbContext dbContext,
    ICurrentTenantService currentTenantService,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IRoleManagementService
{
    public async Task<PagedResponse<RoleDto>> GetRolesAsync(
        PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = BuildVisibleRolesQuery();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(r =>
                (r.Name != null && r.Name.Contains(term)) ||
                r.Code.Contains(term) ||
                r.Description.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);

        var descending = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() switch
        {
            "scope" => descending ? query.OrderByDescending(r => r.Scope) : query.OrderBy(r => r.Scope),
            "createdatutc" => descending ? query.OrderByDescending(r => r.CreatedAtUtc) : query.OrderBy(r => r.CreatedAtUtc),
            _ => descending ? query.OrderByDescending(r => r.Name) : query.OrderBy(r => r.Name)
        };

        var roles = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var roleIds = roles.Select(r => r.Id).ToList();

        var permCounts = await dbContext.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .GroupBy(rp => rp.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count, cancellationToken);

        var userCounts = await dbContext.UserRoles
            .Where(ur => roleIds.Contains(ur.RoleId))
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count, cancellationToken);

        var items = roles.Select(r => new RoleDto(
            r.Id,
            r.TenantId,
            r.Code,
            r.Name ?? string.Empty,
            r.Description,
            r.Scope,
            r.IsSystemRole,
            permCounts.GetValueOrDefault(r.Id, 0),
            userCounts.GetValueOrDefault(r.Id, 0),
            r.CreatedAtUtc)).ToList();

        return new PagedResponse<RoleDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<RoleDetailDto> GetRoleByIdAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var role = await BuildVisibleRolesQuery()
            .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException("Role", roleId);

        var permissions = await (
            from rp in dbContext.RolePermissions
            join p in dbContext.Permissions on rp.PermissionId equals p.Id
            where rp.RoleId == roleId
            orderby p.Code
            select p.Code
        ).ToListAsync(cancellationToken);

        return new RoleDetailDto(
            role.Id,
            role.TenantId,
            role.Code,
            role.Name ?? string.Empty,
            role.Description,
            role.Scope,
            role.IsSystemRole,
            permissions,
            role.CreatedAtUtc);
    }

    public async Task<RoleDetailDto> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var isPlatform = currentTenantService.IsPlatformScope;
        if (!isPlatform && request.Scope == RoleScope.Platform)
        {
            throw new ForbiddenAccessException("Tenant administrators cannot create platform-scoped roles.");
        }

        var normalizedName = request.Name.Trim().ToUpperInvariant();
        var targetTenantId = request.Scope == RoleScope.Platform ? null : currentTenantService.TenantId;

        var duplicateExists = await dbContext.Roles.AnyAsync(
            r => r.TenantId == targetTenantId && r.NormalizedName == normalizedName,
            cancellationToken);

        if (duplicateExists)
        {
            throw new ConflictException($"A role named '{request.Name.Trim()}' already exists in this scope.");
        }

        var now = dateTimeProvider.UtcNow;
        var code = request.Name.Trim().ToLowerInvariant().Replace(' ', '_');

        var role = new ApplicationRole
        {
            Id = Guid.NewGuid(),
            TenantId = targetTenantId,
            Code = code,
            Name = request.Name.Trim(),
            NormalizedName = normalizedName,
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            Description = request.Description.Trim(),
            Scope = request.Scope,
            IsSystemRole = false,
            CreatedAtUtc = now
        };

        dbContext.Roles.Add(role);

        if (request.Permissions is { Count: > 0 })
        {
            await ApplyRolePermissionsAsync(role, request.Permissions, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "ROLE_CREATED",
            nameof(ApplicationRole),
            role.Id.ToString(),
            new { role.Name, role.Scope, role.TenantId },
            targetTenantId,
            cancellationToken: cancellationToken);

        return await GetRoleByIdAsync(role.Id, cancellationToken);
    }

    public async Task<RoleDetailDto> UpdateRoleAsync(
        Guid roleId,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var role = await BuildEditableRoleAsync(roleId, cancellationToken);
        if (role.IsSystemRole)
        {
            throw new ConflictException("Built-in system roles cannot be renamed or deleted.");
        }

        var normalizedName = request.Name.Trim().ToUpperInvariant();
        var duplicateExists = await dbContext.Roles.AnyAsync(
            r => r.Id != roleId && r.TenantId == role.TenantId && r.NormalizedName == normalizedName,
            cancellationToken);

        if (duplicateExists)
        {
            throw new ConflictException($"A role named '{request.Name.Trim()}' already exists in this scope.");
        }

        role.Name = request.Name.Trim();
        role.NormalizedName = normalizedName;
        role.Code = request.Name.Trim().ToLowerInvariant().Replace(' ', '_');
        role.Description = request.Description.Trim();
        role.UpdatedAtUtc = dateTimeProvider.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "ROLE_UPDATED",
            nameof(ApplicationRole),
            role.Id.ToString(),
            new { role.Name, role.Description },
            role.TenantId,
            cancellationToken: cancellationToken);

        return await GetRoleByIdAsync(role.Id, cancellationToken);
    }

    public async Task DeleteRoleAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var role = await BuildEditableRoleAsync(roleId, cancellationToken);
        if (role.IsSystemRole)
        {
            throw new ConflictException("Built-in system roles cannot be deleted.");
        }

        var hasAssignedUsers = await dbContext.UserRoles.AnyAsync(ur => ur.RoleId == roleId, cancellationToken);
        if (hasAssignedUsers)
        {
            throw new ConflictException("Cannot delete a role while users are still assigned to it.");
        }

        dbContext.Roles.Remove(role);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "ROLE_DELETED",
            nameof(ApplicationRole),
            roleId.ToString(),
            new { role.Name },
            role.TenantId,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyCollection<PermissionGroupDto>> GetPermissionCatalogAsync(
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Permissions.AsNoTracking();
        if (!currentTenantService.IsPlatformScope)
        {
            query = query.Where(p => p.Scope == RoleScope.Tenant);
        }

        var permissions = await query
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Select(p => new PermissionDto(p.Id, p.Code, p.Module, p.Name, p.Description, p.Scope))
            .ToListAsync(cancellationToken);

        return permissions
            .GroupBy(p => p.Module)
            .Select(g => new PermissionGroupDto(g.Key, g.ToList()))
            .ToList();
    }

    public async Task<RoleDetailDto> AssignPermissionsAsync(
        Guid roleId,
        AssignRolePermissionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var role = await BuildEditableRoleAsync(roleId, cancellationToken);
        if (string.Equals(role.Name, SystemRoles.PlatformSuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("Platform Super Admin permissions cannot be restricted.");
        }

        var existing = await dbContext.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(cancellationToken);

        dbContext.RolePermissions.RemoveRange(existing);

        var now = dateTimeProvider.UtcNow;
        await ApplyRolePermissionsAsync(role, request.PermissionCodes, now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "ROLE_PERMISSIONS_UPDATED",
            nameof(ApplicationRole),
            role.Id.ToString(),
            new { role.Name, PermissionCount = request.PermissionCodes.Count },
            role.TenantId,
            cancellationToken: cancellationToken);

        return await GetRoleByIdAsync(role.Id, cancellationToken);
    }

    private IQueryable<ApplicationRole> BuildVisibleRolesQuery()
    {
        var query = dbContext.Roles.AsNoTracking();
        if (currentTenantService.IsPlatformScope)
        {
            return query;
        }

        var tenantId = currentTenantService.TenantId;
        return query.Where(r =>
            (r.TenantId == null && r.Scope == RoleScope.Tenant) ||
            r.TenantId == tenantId);
    }

    private async Task<ApplicationRole> BuildEditableRoleAsync(Guid roleId, CancellationToken cancellationToken)
    {
        var role = await dbContext.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException("Role", roleId);

        if (!currentTenantService.IsPlatformScope)
        {
            if (role.Scope == RoleScope.Platform || (role.TenantId.HasValue && role.TenantId != currentTenantService.TenantId))
            {
                throw new TenantIsolationException("You cannot modify roles outside your college tenant scope.");
            }
        }

        return role;
    }

    private async Task ApplyRolePermissionsAsync(
        ApplicationRole role,
        IEnumerable<string> permissionCodes,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var normalizedCodes = permissionCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedCodes.Count == 0)
        {
            return;
        }

        var permissions = await dbContext.Permissions
            .Where(p => normalizedCodes.Contains(p.Code))
            .ToListAsync(cancellationToken);

        if (!currentTenantService.IsPlatformScope && permissions.Any(p => p.Scope == RoleScope.Platform))
        {
            throw new ForbiddenAccessException("Tenant administrators cannot grant platform-scoped permissions.");
        }

        if (permissions.Count != normalizedCodes.Count)
        {
            var found = permissions.Select(p => p.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var unknown = normalizedCodes.Where(c => !found.Contains(c)).ToArray();
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["permissionCodes"] = [$"Unknown permission codes: {string.Join(", ", unknown)}"]
            });
        }

        var actor = currentUserService.Email ?? currentUserService.UserId ?? "system";
        foreach (var permission in permissions)
        {
            dbContext.RolePermissions.Add(RolePermission.Create(role.Id, permission.Id, now, actor));
        }
    }
}
