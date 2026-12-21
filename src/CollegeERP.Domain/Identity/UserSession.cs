using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Identity;

public sealed class UserSession : Entity<Guid>
{
    private UserSession()
    {
    }

    private UserSession(
        Guid id,
        Guid userId,
        Guid? tenantId,
        string sessionTokenHash,
        string deviceName,
        string userAgent,
        string ipAddress,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc) : base(id)
    {
        UserId = userId;
        TenantId = tenantId;
        SessionTokenHash = sessionTokenHash;
        DeviceName = deviceName;
        UserAgent = userAgent;
        IpAddress = ipAddress;
        CreatedAtUtc = createdAtUtc;
        LastActivityAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid UserId { get; private set; }
    public Guid? TenantId { get; private set; }
    public string SessionTokenHash { get; private set; } = string.Empty;
    public string DeviceName { get; private set; } = string.Empty;
    public string UserAgent { get; private set; } = string.Empty;
    public string IpAddress { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset LastActivityAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevokedReason { get; private set; }

    public static UserSession Create(
        Guid userId,
        Guid? tenantId,
        string sessionTokenHash,
        string deviceName,
        string userAgent,
        string ipAddress,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionTokenHash);

        return new UserSession(
            Guid.NewGuid(),
            userId,
            tenantId,
            sessionTokenHash,
            string.IsNullOrWhiteSpace(deviceName) ? "Unknown Device" : deviceName.Trim(),
            string.IsNullOrWhiteSpace(userAgent) ? "Unknown" : userAgent.Trim(),
            string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim(),
            createdAtUtc,
            expiresAtUtc);
    }

    public bool IsActive(DateTimeOffset now) =>
        RevokedAtUtc is null && ExpiresAtUtc > now;

    public void Touch(DateTimeOffset now)
    {
        LastActivityAtUtc = now;
    }

    public void Revoke(DateTimeOffset revokedAtUtc, string reason)
    {
        if (RevokedAtUtc is not null)
        {
            return;
        }

        RevokedAtUtc = revokedAtUtc;
        RevokedReason = reason;
    }
}
