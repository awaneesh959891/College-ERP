using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Infrastructure.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string ConnectionStringName { get; set; } = "CollegeErpDb";

    [Range(5, 300)]
    public int CommandTimeoutSeconds { get; set; } = 30;

    public bool EnableSensitiveDataLogging { get; set; }

    public bool AutoMigrateOnStartup { get; set; }
}
