using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CollegeERP.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used strictly by EF Core CLI tooling for generating migrations.
/// </summary>
public sealed class CollegeErpDbContextFactory : IDesignTimeDbContextFactory<CollegeErpDbContext>
{
    public CollegeErpDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("COLLEGEERP_DESIGNTIME_CONNECTION")
            ?? "Data Source=APL-G7XWLM4;Initial Catalog=CollegeErpDb;Integrated Security=True;Persist Security Info=False;Encrypt=True;TrustServerCertificate=True;Application Name=CollegeERP.Migrations;";

        var optionsBuilder = new DbContextOptionsBuilder<CollegeErpDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(CollegeErpDbContext).Assembly.FullName);
            sql.MigrationsHistoryTable("__EFMigrationsHistory", "platform");
        });

        return new CollegeErpDbContext(optionsBuilder.Options);
    }
}
