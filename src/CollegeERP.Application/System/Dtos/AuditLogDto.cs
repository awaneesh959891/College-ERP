namespace CollegeERP.Application.System.Dtos;

public sealed record AuditLogDto(
    Guid Id,
    Guid? TenantId,
    string ActorId,
    string Action,
    string EntityName,
    string EntityId,
    string? CorrelationId,
    DateTimeOffset OccurredAtUtc);
