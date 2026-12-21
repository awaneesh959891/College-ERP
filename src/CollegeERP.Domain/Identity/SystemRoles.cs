namespace CollegeERP.Domain.Identity;

public sealed record BuiltInRoleDefinition(
    string Code,
    string Name,
    RoleScope Scope,
    string Description);

public static class SystemRoles
{
    public const string PlatformSuperAdmin = "Platform Super Admin";
    public const string PlatformSupportAdmin = "Platform Support Admin";
    public const string CollegeOwner = "College Owner";
    public const string CollegeAdmin = "College Admin";
    public const string Principal = "Principal";
    public const string Hod = "HOD";
    public const string Faculty = "Faculty";
    public const string Student = "Student";
    public const string Parent = "Parent";
    public const string Accountant = "Accountant";
    public const string Librarian = "Librarian";
    public const string HrManager = "HR Manager";
    public const string HostelWarden = "Hostel Warden";
    public const string TransportManager = "Transport Manager";
    public const string PlacementOfficer = "Placement Officer";

    public static readonly IReadOnlyList<BuiltInRoleDefinition> All =
    [
        new("platform_super_admin", PlatformSuperAdmin, RoleScope.Platform, "Full SaaS platform governance, tenant lifecycle, and system administration."),
        new("platform_support_admin", PlatformSupportAdmin, RoleScope.Platform, "Cross-tenant support diagnostics, read-only user assistance, and audit inspection."),
        new("college_owner", CollegeOwner, RoleScope.Tenant, "Top-level institution owner with full tenant configuration, IAM, and governance control."),
        new("college_admin", CollegeAdmin, RoleScope.Tenant, "College operational administrator managing users, roles, sessions, and security settings."),
        new("principal", Principal, RoleScope.Tenant, "Academic and institutional head with oversight across departments, faculty, and audits."),
        new("hod", Hod, RoleScope.Tenant, "Head of Department managing departmental faculty, curriculum, and student oversight."),
        new("faculty", Faculty, RoleScope.Tenant, "Teaching staff with course delivery, attendance, grading, and personal account access."),
        new("student", Student, RoleScope.Tenant, "Enrolled learner with academic portal and personal security access."),
        new("parent", Parent, RoleScope.Tenant, "Guardian account with linked student visibility and personal security access."),
        new("accountant", Accountant, RoleScope.Tenant, "Finance officer managing fees, billing, scholarships, and financial reconciliations."),
        new("librarian", Librarian, RoleScope.Tenant, "Library operations manager overseeing catalog, circulation, and inventory."),
        new("hr_manager", HrManager, RoleScope.Tenant, "Human resources manager handling staff onboarding, directory, and leave workflows."),
        new("hostel_warden", HostelWarden, RoleScope.Tenant, "Residential hostel warden managing room allocations and student welfare."),
        new("transport_manager", TransportManager, RoleScope.Tenant, "Fleet and route administrator managing campus transport operations."),
        new("placement_officer", PlacementOfficer, RoleScope.Tenant, "Career services and placement coordinator managing drives and employer relations.")
    ];

    public static bool IsSystemRole(string roleName) =>
        All.Any(r => string.Equals(r.Name, roleName, StringComparison.OrdinalIgnoreCase));

    public static bool IsPlatformRole(string roleName) =>
        All.Any(r => r.Scope == RoleScope.Platform && string.Equals(r.Name, roleName, StringComparison.OrdinalIgnoreCase));
}
