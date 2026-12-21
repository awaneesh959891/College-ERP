using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Platform;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class SecurityAuditLogger(
    CollegeErpDbContext dbContext,
    ICurrentUserService currentUserService,
    ICurrentTenantService currentTenantService,
    IDateTimeProvider dateTimeProvider,
    IHttpContextAccessor httpContextAccessor) : ISecurityAuditLogger
{
    public async Task LogAsync(
        string action,
        string entityName,
        string entityId,
        object? metadata = null,
        Guid? tenantId = null,
        string? actorOverride = null,
        CancellationToken cancellationToken = default)
    {
        var actor = actorOverride
                    ?? currentUserService.Email
                    ?? currentUserService.UserId
                    ?? "system";

        var correlationId = httpContextAccessor.HttpContext?.Items["CorrelationId"]?.ToString()
                            ?? httpContextAccessor.HttpContext?.TraceIdentifier;

        var metadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata);

        var entry = AuditLog.Create(
            tenantId ?? currentTenantService.TenantId,
            actor,
            action,
            entityName,
            entityId,
            correlationId,
            metadataJson,
            dateTimeProvider.UtcNow);

        dbContext.AuditLogs.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
