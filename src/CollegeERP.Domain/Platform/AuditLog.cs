using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Platform;

/// <summary>
/// Immutable platform-level audit record persisted in the platform schema.
/// </summary>
public sealed class AuditLog : Entity<Guid>
{
    private AuditLog()
    {
    }

    private AuditLog(
        Guid id,
        Guid? tenantId,
        string actorId,
        string action,
        string entityName,
        string entityId,
        string? correlationId,
        string? metadataJson,
        DateTimeOffset occurredAtUtc) : base(id)
    {
        TenantId = tenantId;
        ActorId = actorId;
        Action = action;
        EntityName = entityName;
        EntityId = entityId;
        CorrelationId = correlationId;
        MetadataJson = metadataJson;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid? TenantId { get; private set; }
    public string ActorId { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? CorrelationId { get; private set; }
    public string? MetadataJson { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }

    public static AuditLog Create(
        Guid? tenantId,
        string actorId,
        string action,
        string entityName,
        string entityId,
        string? correlationId,
        string? metadataJson,
        DateTimeOffset occurredAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityName);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);

        return new AuditLog(
            Guid.NewGuid(),
            tenantId,
            actorId.Trim(),
            action.Trim(),
            entityName.Trim(),
            entityId.Trim(),
            correlationId?.Trim(),
            metadataJson,
            occurredAtUtc);
    }
}
