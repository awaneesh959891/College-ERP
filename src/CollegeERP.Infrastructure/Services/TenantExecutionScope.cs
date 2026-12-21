using CollegeERP.Application.Abstractions;

namespace CollegeERP.Infrastructure.Services;

internal sealed record TenantScopeFrame(Guid? TenantId, string? TenantSlug, bool IsPlatformScope);

public sealed class TenantExecutionScope : ITenantExecutionScope
{
    private static readonly AsyncLocal<TenantScopeFrame?> CurrentFrame = new();

    internal static TenantScopeFrame? Current => CurrentFrame.Value;

    public IDisposable BeginTenantScope(Guid tenantId, string? tenantSlug = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        var previous = CurrentFrame.Value;
        CurrentFrame.Value = new TenantScopeFrame(tenantId, tenantSlug, false);
        return new ScopeDisposable(previous);
    }

    public IDisposable BeginPlatformScope()
    {
        var previous = CurrentFrame.Value;
        CurrentFrame.Value = new TenantScopeFrame(null, null, true);
        return new ScopeDisposable(previous);
    }

    private sealed class ScopeDisposable(TenantScopeFrame? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            CurrentFrame.Value = previous;
            _disposed = true;
        }
    }
}
