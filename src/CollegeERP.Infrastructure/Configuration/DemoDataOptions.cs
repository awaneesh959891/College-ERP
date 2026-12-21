namespace CollegeERP.Infrastructure.Configuration;

public sealed class DemoDataOptions
{
    public const string SectionName = "DemoData";

    public bool Enabled { get; set; }
    public string DefaultPassword { get; set; } = string.Empty;
}
