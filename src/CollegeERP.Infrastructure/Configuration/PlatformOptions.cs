using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Infrastructure.Configuration;

public sealed class PlatformOptions
{
    public const string SectionName = "Platform";

    [Required]
    public string ServiceName { get; set; } = "CollegeERP Platform API";

    [Required]
    public string Version { get; set; } = "1.0.0";

    [EmailAddress]
    public string SupportEmail { get; set; } = "support@collegeerp.local";
}
