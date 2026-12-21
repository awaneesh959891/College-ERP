using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Platform;

/// <summary>
/// Transactional outbox entry for reliable asynchronous cross-module and future microservice event publishing.
/// </summary>
public sealed class OutboxMessage : Entity<Guid>
{
    private OutboxMessage()
    {
    }

    private OutboxMessage(
        Guid id,
        Guid? tenantId,
        string type,
        string payloadJson,
        DateTimeOffset occurredAtUtc) : base(id)
    {
        TenantId = tenantId;
        Type = type;
        PayloadJson = payloadJson;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid? TenantId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public string? Error { get; private set; }
    public int RetryCount { get; private set; }

    public static OutboxMessage Create(
        Guid? tenantId,
        string type,
        string payloadJson,
        DateTimeOffset occurredAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadJson);

        return new OutboxMessage(
            Guid.NewGuid(),
            tenantId,
            type.Trim(),
            payloadJson,
            occurredAtUtc);
    }

    public void MarkProcessed(DateTimeOffset processedAtUtc)
    {
        ProcessedAtUtc = processedAtUtc;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        Error = error.Length > 2000 ? error[..2000] : error;
        RetryCount++;
    }
}
