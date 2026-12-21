using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Persistence.Interceptors;
using CollegeERP.Infrastructure.Tenancy.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestWebhookSecret = "integration-test-hmac-webhook-secret-2026";
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "100");
        builder.UseSetting("RateLimiting:ApiPermitLimit", "500");
        builder.UseSetting("Payments:WebhookSecret", TestWebhookSecret);
        builder.UseSetting("DemoData:Enabled", "false");
        builder.UseSetting("Email:SmtpHost", "");

        builder.ConfigureServices(services =>
        {
            services.AddDataProtection()
                .UseEphemeralDataProtectionProvider();

            services.RemoveAll<IDbContextOptionsConfiguration<CollegeErpDbContext>>();
            services.RemoveAll<DbContextOptions<CollegeErpDbContext>>();
            services.RemoveAll<CollegeErpDbContext>();

            services.AddDbContext<CollegeErpDbContext>((sp, options) =>
            {
                options.UseSqlite(_connection);
                options.AddInterceptors(
                    sp.GetRequiredService<AuditableEntityInterceptor>(),
                    sp.GetRequiredService<TenantEnforcementInterceptor>());
            });
        });
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        var seeder = scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>();
        await seeder.SeedAsync();

        var tenancySeeder = scope.ServiceProvider.GetRequiredService<TenancyDatabaseSeeder>();
        await tenancySeeder.SeedAsync();
    }

    public new async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        await base.DisposeAsync();
    }
}
