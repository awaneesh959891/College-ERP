namespace CollegeERP.Application.Identity.Dtos;

public sealed record UserListItemDto(
    Guid Id,
    Guid? TenantId,
    string Email,
    string FirstName,
    string LastName,
    string DisplayName,
    string? JobTitle,
    bool IsActive,
    bool EmailConfirmed,
    bool MfaEnabled,
    bool IsLockedOut,
    DateTimeOffset? LockoutEndUtc,
    DateTimeOffset? LastLoginAtUtc,
    IReadOnlyCollection<string> Roles,
    DateTimeOffset CreatedAtUtc);

public sealed record UserDetailDto(
    Guid Id,
    Guid? TenantId,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? JobTitle,
    string TimeZone,
    string Locale,
    bool IsActive,
    bool EmailConfirmed,
    bool MfaEnabled,
    bool IsLockedOut,
    DateTimeOffset? LockoutEndUtc,
    int AccessFailedCount,
    DateTimeOffset? LastLoginAtUtc,
    string? LastLoginIp,
    IReadOnlyCollection<Guid> RoleIds,
    IReadOnlyCollection<string> Roles,
    int ActiveSessionCount,
    DateTimeOffset CreatedAtUtc);

public sealed class UserFilterRequest
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public string? SortBy { get; init; }
    public string SortDirection { get; init; } = "asc";
    public Guid? RoleId { get; init; }
    public bool? IsActive { get; init; }
    public bool? IsLockedOut { get; init; }
}

public sealed record InviteUserRequest(
    string Email,
    string FirstName,
    string LastName,
    Guid RoleId);

public sealed record InvitationDto(
    Guid Id,
    Guid? TenantId,
    string Email,
    string FirstName,
    string LastName,
    Guid RoleId,
    string RoleName,
    string Status,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? AcceptedAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record UpdateUserRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? JobTitle,
    bool IsActive);

public sealed record AssignUserRolesRequest(
    IReadOnlyCollection<Guid> RoleIds);

public sealed record LockUserRequest(
    bool Lock,
    int? DurationMinutes = null,
    string? Reason = null);

public sealed class LoginHistoryFilterRequest
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public string? SortBy { get; init; }
    public string SortDirection { get; init; } = "desc";
    public bool? Succeeded { get; init; }
    public bool? SuspiciousOnly { get; init; }
}
