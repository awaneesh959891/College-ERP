using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Identity;

public sealed class LoginHistoryEntry : Entity<Guid>
{
    private LoginHistoryEntry()
    {
    }

    private LoginHistoryEntry(
        Guid id,
        Guid? userId,
        Guid? tenantId,
        string email,
        bool succeeded,
        string? failureReason,
        string ipAddress,
        string userAgent,
        bool isSuspicious,
        string? suspiciousReason,
        string? correlationId,
        DateTimeOffset occurredAtUtc) : base(id)
    {
        UserId = userId;
        TenantId = tenantId;
        Email = email;
        Succeeded = succeeded;
        FailureReason = failureReason;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        IsSuspicious = isSuspicious;
        SuspiciousReason = suspiciousReason;
        CorrelationId = correlationId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid? UserId { get; private set; }
    public Guid? TenantId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public bool Succeeded { get; private set; }
    public string? FailureReason { get; private set; }
    public string IpAddress { get; private set; } = string.Empty;
    public string UserAgent { get; private set; } = string.Empty;
    public bool IsSuspicious { get; private set; }
    public string? SuspiciousReason { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }

    public static LoginHistoryEntry Create(
        Guid? userId,
        Guid? tenantId,
        string email,
        bool succeeded,
        string? failureReason,
        string ipAddress,
        string userAgent,
        bool isSuspicious,
        string? suspiciousReason,
        string? correlationId,
        DateTimeOffset occurredAtUtc)
    {
        return new LoginHistoryEntry(
            Guid.NewGuid(),
            userId,
            tenantId,
            email.Trim().ToLowerInvariant(),
            succeeded,
            failureReason,
            string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim(),
            string.IsNullOrWhiteSpace(userAgent) ? "Unknown" : userAgent.Trim(),
            isSuspicious,
            suspiciousReason,
            correlationId,
            occurredAtUtc);
    }
}
