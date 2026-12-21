using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Common;
using CollegeERP.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class TenantEnforcementTests
{
    private sealed class StubTenantService(Guid? tenantId) : ICurrentTenantService
    {
        public Guid? TenantId => tenantId;
        public string? TenantSlug => tenantId?.ToString("N");
        public bool HasTenant => tenantId.HasValue;
        public bool IsPlatformScope => !tenantId.HasValue;
    }

    private sealed class StubDateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }

    private sealed class StubUserService : ICurrentUserService
    {
        public string? UserId => "test-user";
        public string? Email => "test@collegeerp.edu";
        public bool IsAuthenticated => true;
        public bool HasPermission(string permissionCode) => false;
    }

    private sealed class SampleTenantRecord : AuditableEntity<Guid>, ITenantEntity
    {
        public SampleTenantRecord(Guid id, Guid tenantId, string label) : base(id)
        {
            TenantId = tenantId;
            Label = label;
        }

        private SampleTenantRecord()
        {
        }

        public Guid TenantId { get; private set; }
        public string Label { get; private set; } = string.Empty;
        public void SetTenantId(Guid tenantId) => TenantId = tenantId;
    }

    private sealed class SampleTenantDbContext(DbContextOptions<SampleTenantDbContext> options) : DbContext(options)
    {
        public DbSet<SampleTenantRecord> Records => Set<SampleTenantRecord>();
    }

    [Fact]
    public async Task TenantEnforcementInterceptor_ShouldAutoAssignTenant_AndRejectCrossTenantMutation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var interceptor = new TenantEnforcementInterceptor(new StubTenantService(tenantA));
        var auditInterceptor = new AuditableEntityInterceptor(new StubDateTimeProvider(), new StubUserService());

        var options = new DbContextOptionsBuilder<SampleTenantDbContext>()
            .UseSqlite("DataSource=:memory:")
            .AddInterceptors(auditInterceptor, interceptor)
            .Options;

        await using var context = new SampleTenantDbContext(options);
        await context.Database.OpenConnectionAsync();
        await context.Database.EnsureCreatedAsync();

        var ownRecord = new SampleTenantRecord(Guid.NewGuid(), Guid.Empty, "Tenant A Item");
        context.Records.Add(ownRecord);
        await context.SaveChangesAsync();

        ownRecord.TenantId.ShouldBe(tenantA);
        ownRecord.CreatedBy.ShouldBe("test-user");

        var foreignRecord = new SampleTenantRecord(Guid.NewGuid(), tenantB, "Tenant B Item");
        context.Records.Add(foreignRecord);

        await Should.ThrowAsync<TenantIsolationException>(() => context.SaveChangesAsync());
    }
}
