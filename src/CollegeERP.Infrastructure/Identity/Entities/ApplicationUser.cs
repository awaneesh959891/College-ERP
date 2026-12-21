using CollegeERP.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace CollegeERP.Infrastructure.Identity.Entities;

public sealed class ApplicationUser : IdentityUser<Guid>, ISoftDeletable
{
    public Guid? TenantId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public string Locale { get; set; } = "en-IN";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLoginAtUtc { get; set; }
    public string? LastLoginIp { get; set; }
    public DateTimeOffset? PasswordChangedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAtUtc { get; private set; }
    public string? DeletedBy { get; private set; }

    public string DisplayName => $"{FirstName} {LastName}".Trim();

    public void SoftDelete(DateTimeOffset deletedAtUtc, string? deletedBy)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAtUtc = deletedAtUtc;
        DeletedBy = deletedBy;
    }

    public void Restore()
    {
        IsDeleted = false;
        IsActive = true;
        DeletedAtUtc = null;
        DeletedBy = null;
    }
}
