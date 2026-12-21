using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Identity;

namespace CollegeERP.Infrastructure.Identity.Entities;

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole()
    {
    }

    public ApplicationRole(string roleName) : base(roleName)
    {
    }

    public Guid? TenantId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RoleScope Scope { get; set; } = RoleScope.Tenant;
    public bool IsSystemRole { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
}
