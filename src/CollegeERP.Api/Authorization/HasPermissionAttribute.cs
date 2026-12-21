using Microsoft.AspNetCore.Authorization;

namespace CollegeERP.Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class HasPermissionAttribute(params string[] permissions)
    : AuthorizeAttribute(policy: $"{PolicyPrefix}{string.Join('|', permissions)}")
{
    public const string PolicyPrefix = "Permission:";
}
