namespace CollegeERP.Infrastructure.Identity.Configuration;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string FromAddress { get; set; } = "no-reply@collegeerp.local";
    public string FromName { get; set; } = "CollegeERP Security";
    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string? Username { get; set; }
    public string? Password { get; set; }
}

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    public string ClientAppBaseUrl { get; set; } = "http://localhost:4200";
    public int SessionLifetimeHours { get; set; } = 24;
    public int RememberMeSessionLifetimeDays { get; set; } = 14;
    public int InvitationExpiryHours { get; set; } = 72;
    public int PasswordHistoryLimit { get; set; } = 5;
    public int SuspiciousFailureThreshold { get; set; } = 3;
    public bool RequireConfirmedEmail { get; set; } = true;
}

public sealed class OidcProviderOptions
{
    public string Scheme { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public bool Enabled { get; set; }
}

public sealed class OidcOptions
{
    public const string SectionName = "Authentication:Oidc";

    public List<OidcProviderOptions> Providers { get; set; } = [];
}

public sealed class BootstrapAdminOptions
{
    public const string SectionName = "BootstrapAdmin";

    public string? Email { get; set; }
    public string? Password { get; set; }
    public string FirstName { get; set; } = "Platform";
    public string LastName { get; set; } = "Administrator";
}
