using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using Microsoft.Extensions.Caching.Memory;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class TenantCacheService(
    IMemoryCache memoryCache,
    ITenantAccessGuard tenantAccessGuard) : ITenantCacheService
{
    public string BuildTenantKey(Guid tenantId, string key)
    {
        if (tenantId == Guid.Empty)
        {
            throw new TenantIsolationException("TenantId is required to construct a tenant cache key.");
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Cache key cannot be empty.", nameof(key));
        }

        var normalizedKey = key.Trim();
        if (normalizedKey.StartsWith("tenant:", StringComparison.OrdinalIgnoreCase))
        {
            throw new TenantIsolationException("Tenant cache keys must not manually embed another tenant prefix.");
        }

        return $"tenant:{tenantId:N}:{normalizedKey}";
    }

    public Task<T?> GetAsync<T>(Guid tenantId, string key, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);
        var fullKey = BuildTenantKey(tenantId, key);
        return Task.FromResult(memoryCache.TryGetValue(fullKey, out T? value) ? value : default);
    }

    public Task SetAsync<T>(Guid tenantId, string key, T value, TimeSpan? ttl = null, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);
        var fullKey = BuildTenantKey(tenantId, key);
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl ?? TimeSpan.FromMinutes(10)
        };
        memoryCache.Set(fullKey, value, options);
        return Task.CompletedTask;
    }

    public async Task<T> GetOrCreateAsync<T>(
        Guid tenantId,
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);
        var fullKey = BuildTenantKey(tenantId, key);

        if (memoryCache.TryGetValue(fullKey, out T? cached) && cached is not null)
        {
            return cached;
        }

        var value = await factory(cancellationToken);
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl ?? TimeSpan.FromMinutes(10)
        };
        memoryCache.Set(fullKey, value, options);
        return value;
    }

    public Task RemoveAsync(Guid tenantId, string key, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);
        var fullKey = BuildTenantKey(tenantId, key);
        memoryCache.Remove(fullKey);
        return Task.CompletedTask;
    }
}
