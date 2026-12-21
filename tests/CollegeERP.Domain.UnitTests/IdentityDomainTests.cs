using CollegeERP.Domain.Identity;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests;

public sealed class IdentityDomainTests
{
    [Fact]
    public void SystemRoles_ShouldContainAll15RequiredRoles()
    {
        SystemRoles.All.Count.ShouldBe(15);
        SystemRoles.All.Count(r => r.Scope == RoleScope.Platform).ShouldBe(2);
        SystemRoles.All.Count(r => r.Scope == RoleScope.Tenant).ShouldBe(13);

        SystemRoles.IsPlatformRole(SystemRoles.PlatformSuperAdmin).ShouldBeTrue();
        SystemRoles.IsPlatformRole(SystemRoles.CollegeOwner).ShouldBeFalse();
    }

    [Fact]
    public void Permissions_ShouldGrantAllPermissionsToPlatformSuperAdmin_AndOnlyTenantPermissionsToCollegeOwner()
    {
        var superAdminPerms = Permissions.GetDefaultPermissionsForRole(SystemRoles.PlatformSuperAdmin);
        var ownerPerms = Permissions.GetDefaultPermissionsForRole(SystemRoles.CollegeOwner);

        superAdminPerms.Count.ShouldBe(Permissions.All.Count);
        ownerPerms.ShouldNotContain(Permissions.Security.SettingsManage);
        ownerPerms.ShouldContain(Permissions.Users.Invite);
        ownerPerms.ShouldContain(Permissions.Roles.AssignPermissions);
    }

    [Fact]
    public void UserSession_ShouldTrackActiveAndRevokedState()
    {
        var now = DateTimeOffset.UtcNow;
        var session = UserSession.Create(
            Guid.NewGuid(),
            null,
            "hash-1",
            "Chrome on Windows",
            "Mozilla/5.0",
            "127.0.0.1",
            now,
            now.AddHours(8));

        session.IsActive(now).ShouldBeTrue();

        session.Revoke(now.AddMinutes(5), "Revoked in test");
        session.IsActive(now.AddMinutes(6)).ShouldBeFalse();
        session.RevokedReason.ShouldBe("Revoked in test");
    }

    [Fact]
    public void UserInvitation_ShouldTransitionFromPendingToAcceptedOrRevoked()
    {
        var now = DateTimeOffset.UtcNow;
        var inv = UserInvitation.Create(
            null,
            "Faculty@College.EDU ",
            "Jane",
            "Doe",
            Guid.NewGuid(),
            "token-hash",
            now.AddDays(3),
            Guid.NewGuid(),
            now);

        inv.Email.ShouldBe("faculty@college.edu");
        inv.IsPending(now).ShouldBeTrue();
        inv.IsPending(now.AddDays(4)).ShouldBeFalse();

        inv.MarkAccepted(now.AddHours(1));
        inv.IsPending(now.AddHours(2)).ShouldBeFalse();
    }
}
