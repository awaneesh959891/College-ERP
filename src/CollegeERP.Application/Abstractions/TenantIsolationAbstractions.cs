using CollegeERP.Domain.Tenancy;

namespace CollegeERP.Application.Abstractions;

public interface ITenantExecutionScope
{
    IDisposable BeginTenantScope(Guid tenantId, string? tenantSlug = null);
    IDisposable BeginPlatformScope();
}

public interface ITenantAccessGuard
{
    void EnsureTenantAccess(Guid targetTenantId);
    Guid RequireCurrentTenantId();
}

public sealed record StoredTenantFile(
    string StorageKey,
    string FileName,
    string ContentType,
    long SizeBytes);

public sealed record TenantFileStreamResult(
    Stream Content,
    string FileName,
    string ContentType,
    long SizeBytes);

public interface ITenantFileStorageService
{
    Task<StoredTenantFile> SaveAsync(
        Guid tenantId,
        string category,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<TenantFileStreamResult> OpenReadAsync(
        Guid tenantId,
        string storageKey,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid tenantId,
        string storageKey,
        CancellationToken cancellationToken = default);

    Task<long> GetTenantStorageUsageBytesAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);
}

public interface ITenantCacheService
{
    string BuildTenantKey(Guid tenantId, string key);

    Task<T?> GetAsync<T>(
        Guid tenantId,
        string key,
        CancellationToken cancellationToken = default);

    Task SetAsync<T>(
        Guid tenantId,
        string key,
        T value,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default);

    Task<T> GetOrCreateAsync<T>(
        Guid tenantId,
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        Guid tenantId,
        string key,
        CancellationToken cancellationToken = default);
}

public interface ITenantFeatureService
{
    Task<bool> IsFeatureEnabledAsync(
        Guid tenantId,
        string featureKey,
        CancellationToken cancellationToken = default);

    Task EnsureFeatureEnabledAsync(
        Guid tenantId,
        string featureKey,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, bool>> GetEffectiveFeaturesAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);
}

public interface ITenantUsageLimitService
{
    Task<Tenancy.Dtos.CollegeUsageDto> GetUsageSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    Task EnsureWithinLimitAsync(
        Guid tenantId,
        UsageResourceType resource,
        long additionalCount = 1,
        CancellationToken cancellationToken = default);
}
