using CollegeERP.Application.Abstractions;
using CollegeERP.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CollegeERP.Infrastructure.Persistence.Interceptors;

public sealed class AuditableEntityInterceptor(
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUserService) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAuditMetadata(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditMetadata(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAuditMetadata(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var utcNow = dateTimeProvider.UtcNow;
        var actor = currentUserService.UserId ?? "system";

        foreach (var entry in context.ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.SoftDelete(utcNow, actor);
            }
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            var entityType = entry.Entity.GetType();
            if (!IsAuditableEntity(entityType))
            {
                continue;
            }

            if (entry.State == EntityState.Added)
            {
                entityType.GetMethod(nameof(AuditableEntity<Guid>.SetCreated))?.Invoke(entry.Entity, [utcNow, actor]);
            }
            else if (entry.State == EntityState.Modified)
            {
                entityType.GetMethod(nameof(AuditableEntity<Guid>.SetUpdated))?.Invoke(entry.Entity, [utcNow, actor]);
            }
        }
    }

    private static bool IsAuditableEntity(Type type)
    {
        var current = type;
        while (current is not null && current != typeof(object))
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(AuditableEntity<>))
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }
}
