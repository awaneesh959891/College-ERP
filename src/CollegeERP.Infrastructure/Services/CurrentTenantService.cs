using CollegeERP.Application.Abstractions;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Http;

namespace CollegeERP.Infrastructure.Services;

public sealed class CurrentTenantService(IHttpContextAccessor httpContextAccessor) : ICurrentTenantService
{
    public const string TenantIdClaim = "tenant_id";
    public const string TenantSlugClaim = "tenant_slug";
    internal const string TargetCollegeHeaderName = "X-Target-College-Id";

    internal Guid? RequestedTargetCollegeIdHeader
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext?.Request.Headers.TryGetValue(TargetCollegeHeaderName, out var rawHeader) == true &&
                Guid.TryParse(rawHeader.ToString().Trim(), out var parsedHeader) &&
                parsedHeader != Guid.Empty)
            {
                return parsedHeader;
            }

            return null;
        }
    }

    public Guid? TenantId
    {
        get
        {
            if (TenantExecutionScope.Current is { } scope)
            {
                return scope.TenantId;
            }

            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext?.User.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var claimValue = httpContext.User.FindFirst(TenantIdClaim)?.Value;
            return Guid.TryParse(claimValue, out var claimTenantId) ? claimTenantId : null;
        }
    }

    public string? TenantSlug
    {
        get
        {
            if (TenantExecutionScope.Current is { } scope)
            {
                return scope.TenantSlug;
            }

            var httpContext = httpContextAccessor.HttpContext;
            return httpContext?.User.Identity?.IsAuthenticated == true
                ? httpContext.User.FindFirst(TenantSlugClaim)?.Value
                : null;
        }
    }

    public bool HasTenant => TenantId.HasValue;

    public bool IsPlatformScope
    {
        get
        {
            if (TenantExecutionScope.Current is { } scope)
            {
                return scope.IsPlatformScope;
            }

            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext is null)
            {
                // Startup migrations/design-time DbContext execution without an HTTP request
                return true;
            }

            if (httpContext.User.Identity?.IsAuthenticated != true)
            {
                return false;
            }

            if (TenantId.HasValue)
            {
                return false;
            }

            return httpContext.User.IsInRole(SystemRoles.PlatformSuperAdmin) ||
                   httpContext.User.IsInRole(SystemRoles.PlatformSupportAdmin);
        }
    }
}
