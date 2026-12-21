using CollegeERP.Application.Abstractions;
using CollegeERP.Domain.Identity;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class IdentityDatabaseSeeder(
    CollegeErpDbContext dbContext,
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IDateTimeProvider dateTimeProvider,
    IOptions<BootstrapAdminOptions> bootstrapOptions,
    ILogger<IdentityDatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;

        // 1. Seed permissions
        var existingPermissions = await dbContext.Permissions
            .ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var def in Permissions.All)
        {
            if (!existingPermissions.ContainsKey(def.Code))
            {
                var permission = Permission.Create(def.Code, def.Module, def.Name, def.Description, def.Scope);
                dbContext.Permissions.Add(permission);
                existingPermissions[def.Code] = permission;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // 2. Seed all 15 built-in roles + default permission grants
        var existingRoleGrants = await dbContext.RolePermissions
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync(cancellationToken);
        var grantSet = existingRoleGrants.Select(x => (x.RoleId, x.PermissionId)).ToHashSet();

        foreach (var roleDef in SystemRoles.All)
        {
            var normalizedName = roleDef.Name.ToUpperInvariant();
            var role = await dbContext.Roles
                .FirstOrDefaultAsync(r => r.TenantId == null && r.NormalizedName == normalizedName, cancellationToken);

            if (role is null)
            {
                role = new ApplicationRole
                {
                    Id = Guid.NewGuid(),
                    TenantId = null,
                    Code = roleDef.Code,
                    Name = roleDef.Name,
                    NormalizedName = normalizedName,
                    Description = roleDef.Description,
                    Scope = roleDef.Scope,
                    IsSystemRole = true,
                    CreatedAtUtc = now
                };

                var createResult = await roleManager.CreateAsync(role);
                if (!createResult.Succeeded)
                {
                    logger.LogWarning(
                        "Failed to seed built-in role {RoleName}: {Errors}",
                        roleDef.Name,
                        string.Join("; ", createResult.Errors.Select(e => e.Description)));
                    continue;
                }
            }

            foreach (var permCode in Permissions.GetDefaultPermissionsForRole(roleDef.Name))
            {
                if (existingPermissions.TryGetValue(permCode, out var perm) && !grantSet.Contains((role.Id, perm.Id)))
                {
                    dbContext.RolePermissions.Add(RolePermission.Create(role.Id, perm.Id, now, "system-seed"));
                    grantSet.Add((role.Id, perm.Id));
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // 3. Optional Bootstrap Platform Super Admin via env/user-secrets (never hardcoded!)
        var admin = bootstrapOptions.Value;
        if (!string.IsNullOrWhiteSpace(admin.Email) && !string.IsNullOrWhiteSpace(admin.Password))
        {
            var normalizedEmail = admin.Email.Trim().ToLowerInvariant();
            var existingAdmin = await dbContext.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail.ToUpperInvariant(), cancellationToken);

            if (existingAdmin is null)
            {
                var superAdminUser = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    TenantId = null,
                    UserName = normalizedEmail,
                    Email = normalizedEmail,
                    FirstName = string.IsNullOrWhiteSpace(admin.FirstName) ? "Platform" : admin.FirstName.Trim(),
                    LastName = string.IsNullOrWhiteSpace(admin.LastName) ? "Admin" : admin.LastName.Trim(),
                    JobTitle = "Platform Super Administrator",
                    TimeZone = "Asia/Kolkata",
                    Locale = "en-IN",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAtUtc = now,
                    PasswordChangedAtUtc = now
                };

                var created = await userManager.CreateAsync(superAdminUser, admin.Password);
                if (created.Succeeded)
                {
                    await userManager.AddToRoleAsync(superAdminUser, SystemRoles.PlatformSuperAdmin);
                    await IdentityHelpers.RecordPasswordHistoryAsync(
                        dbContext,
                        superAdminUser.Id,
                        superAdminUser.PasswordHash,
                        now,
                        5,
                        cancellationToken);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    logger.LogInformation("Provisioned Platform Super Admin {Email} from configuration.", superAdminUser.Email);
                }
                else
                {
                    logger.LogWarning(
                        "Failed to provision Bootstrap Platform Super Admin {Email}: {Errors}",
                        normalizedEmail,
                        string.Join("; ", created.Errors.Select(e => e.Description)));
                }
            }
            else
            {
                if (existingAdmin.IsDeleted)
                {
                    existingAdmin.Restore();
                }

                existingAdmin.TenantId = null;
                existingAdmin.EmailConfirmed = true;
                existingAdmin.IsActive = true;

                if (!await userManager.IsInRoleAsync(existingAdmin, SystemRoles.PlatformSuperAdmin))
                {
                    await userManager.AddToRoleAsync(existingAdmin, SystemRoles.PlatformSuperAdmin);
                }

                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
