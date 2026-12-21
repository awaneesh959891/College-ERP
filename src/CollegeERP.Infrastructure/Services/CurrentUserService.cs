using System.Security.Claims;
using CollegeERP.Application.Abstractions;
using CollegeERP.Infrastructure.Identity.Services;
using Microsoft.AspNetCore.Http;

namespace CollegeERP.Infrastructure.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public string? UserId =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? httpContextAccessor.HttpContext?.User.FindFirstValue("sub");

    public string? Email =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email)
        ?? httpContextAccessor.HttpContext?.User.FindFirstValue("email");

    public bool IsAuthenticated =>
        httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;

    public bool HasPermission(string permissionCode) =>
        httpContextAccessor.HttpContext?.User.HasClaim(c =>
            c.Type == IdentityHelpers.PermissionClaim &&
            string.Equals(c.Value, permissionCode, StringComparison.OrdinalIgnoreCase)) ?? false;
}
