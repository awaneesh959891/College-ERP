namespace CollegeERP.Domain.Identity;

public sealed class RolePermission
{
    private RolePermission()
    {
    }

    private RolePermission(Guid roleId, Guid permissionId, DateTimeOffset grantedAtUtc, string? grantedBy)
    {
        RoleId = roleId;
        PermissionId = permissionId;
        GrantedAtUtc = grantedAtUtc;
        GrantedBy = grantedBy;
    }

    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }
    public DateTimeOffset GrantedAtUtc { get; private set; }
    public string? GrantedBy { get; private set; }

    public static RolePermission Create(Guid roleId, Guid permissionId, DateTimeOffset grantedAtUtc, string? grantedBy)
        => new(roleId, permissionId, grantedAtUtc, grantedBy);
}
