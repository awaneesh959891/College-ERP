using CollegeERP.Domain.Identity;
using CollegeERP.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Identity;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("Users", "identity");

        builder.Property(x => x.FirstName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.LastName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.JobTitle).HasMaxLength(120);
        builder.Property(x => x.TimeZone).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Locale).IsRequired().HasMaxLength(16);
        builder.Property(x => x.LastLoginIp).HasMaxLength(64);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => x.TenantId).HasDatabaseName("IX_Users_TenantId");
    }
}

public sealed class ApplicationRoleConfiguration : IEntityTypeConfiguration<ApplicationRole>
{
    public void Configure(EntityTypeBuilder<ApplicationRole> builder)
    {
        builder.ToTable("Roles", "identity");

        builder.Property(x => x.Code).IsRequired().HasMaxLength(96);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(256);

        // Replace default global NormalizedName uniqueness with tenant-scoped uniqueness.
        var defaultIndex = builder.Metadata.GetIndexes()
            .FirstOrDefault(i => i.GetDatabaseName() == "RoleNameIndex");
        if (defaultIndex is not null)
        {
            builder.Metadata.RemoveIndex(defaultIndex);
        }

        builder.HasIndex(x => new { x.TenantId, x.NormalizedName })
            .IsUnique()
            .HasFilter(null)
            .HasDatabaseName("IX_Roles_TenantId_NormalizedName");
    }
}

public sealed class IdentityJoinTablesConfiguration :
    IEntityTypeConfiguration<IdentityUserRole<Guid>>,
    IEntityTypeConfiguration<IdentityUserClaim<Guid>>,
    IEntityTypeConfiguration<IdentityUserLogin<Guid>>,
    IEntityTypeConfiguration<IdentityUserToken<Guid>>,
    IEntityTypeConfiguration<IdentityRoleClaim<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserRole<Guid>> builder)
        => builder.ToTable("UserRoles", "identity");

    public void Configure(EntityTypeBuilder<IdentityUserClaim<Guid>> builder)
        => builder.ToTable("UserClaims", "identity");

    public void Configure(EntityTypeBuilder<IdentityUserLogin<Guid>> builder)
        => builder.ToTable("UserLogins", "identity");

    public void Configure(EntityTypeBuilder<IdentityUserToken<Guid>> builder)
        => builder.ToTable("UserTokens", "identity");

    public void Configure(EntityTypeBuilder<IdentityRoleClaim<Guid>> builder)
        => builder.ToTable("RoleClaims", "identity");
}

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions", "identity");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Module).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(256);
        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("IX_Permissions_Code");
    }
}

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions", "identity");
        builder.HasKey(x => new { x.RoleId, x.PermissionId });
        builder.Property(x => x.GrantedBy).HasMaxLength(128);

        builder.HasOne<ApplicationRole>()
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Permission>()
            .WithMany()
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserInvitationConfiguration : IEntityTypeConfiguration<UserInvitation>
{
    public void Configure(EntityTypeBuilder<UserInvitation> builder)
    {
        builder.ToTable("UserInvitations", "identity");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
        builder.Property(x => x.FirstName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.LastName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("IX_UserInvitations_TokenHash");
        builder.HasIndex(x => new { x.TenantId, x.Email }).HasDatabaseName("IX_UserInvitations_TenantId_Email");
    }
}

public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions", "identity");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SessionTokenHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.DeviceName).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UserAgent).IsRequired().HasMaxLength(512);
        builder.Property(x => x.IpAddress).IsRequired().HasMaxLength(64);
        builder.Property(x => x.RevokedReason).HasMaxLength(256);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.UserId, x.RevokedAtUtc }).HasDatabaseName("IX_UserSessions_UserId_RevokedAtUtc");
    }
}

public sealed class LoginHistoryEntryConfiguration : IEntityTypeConfiguration<LoginHistoryEntry>
{
    public void Configure(EntityTypeBuilder<LoginHistoryEntry> builder)
    {
        builder.ToTable("LoginHistory", "identity");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
        builder.Property(x => x.FailureReason).HasMaxLength(256);
        builder.Property(x => x.IpAddress).IsRequired().HasMaxLength(64);
        builder.Property(x => x.UserAgent).IsRequired().HasMaxLength(512);
        builder.Property(x => x.SuspiciousReason).HasMaxLength(256);
        builder.Property(x => x.CorrelationId).HasMaxLength(128);
        builder.HasIndex(x => x.OccurredAtUtc).HasDatabaseName("IX_LoginHistory_OccurredAtUtc");
        builder.HasIndex(x => new { x.TenantId, x.OccurredAtUtc }).HasDatabaseName("IX_LoginHistory_TenantId_OccurredAtUtc");
        builder.HasIndex(x => x.UserId).HasDatabaseName("IX_LoginHistory_UserId");
    }
}

public sealed class PasswordHistoryEntryConfiguration : IEntityTypeConfiguration<PasswordHistoryEntry>
{
    public void Configure(EntityTypeBuilder<PasswordHistoryEntry> builder)
    {
        builder.ToTable("PasswordHistory", "identity");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PasswordHash).IsRequired().HasMaxLength(512);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.UserId, x.CreatedAtUtc }).HasDatabaseName("IX_PasswordHistory_UserId_CreatedAtUtc");
    }
}
