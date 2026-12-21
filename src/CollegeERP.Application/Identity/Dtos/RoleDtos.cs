using CollegeERP.Domain.Identity;

namespace CollegeERP.Application.Identity.Dtos;

public sealed record PermissionDto(
    Guid Id,
    string Code,
    string Module,
    string Name,
    string Description,
    RoleScope Scope);

public sealed record PermissionGroupDto(
    string Module,
    IReadOnlyCollection<PermissionDto> Permissions);

public sealed record RoleDto(
    Guid Id,
    Guid? TenantId,
    string Code,
    string Name,
    string Description,
    RoleScope Scope,
    bool IsSystemRole,
    int PermissionCount,
    int UserCount,
    DateTimeOffset CreatedAtUtc);

public sealed record RoleDetailDto(
    Guid Id,
    Guid? TenantId,
    string Code,
    string Name,
    string Description,
    RoleScope Scope,
    bool IsSystemRole,
    IReadOnlyCollection<string> Permissions,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateRoleRequest(
    string Name,
    string Description,
    RoleScope Scope = RoleScope.Tenant,
    IReadOnlyCollection<string>? Permissions = null);

public sealed record UpdateRoleRequest(
    string Name,
    string Description);

public sealed record AssignRolePermissionsRequest(
    IReadOnlyCollection<string> PermissionCodes);
