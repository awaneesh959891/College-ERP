using System.Text.RegularExpressions;
using CollegeERP.Application.SaasPlatform.Dtos;
using FluentValidation;

namespace CollegeERP.Application.SaasPlatform.Validators;

internal static partial class SaasValidationHelpers
{
    [GeneratedRegex(@"^(?=.{3,253}$)(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,}$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HostnameRegex();

    public static bool BeValidDomain(string? domain)
        => !string.IsNullOrWhiteSpace(domain) && HostnameRegex().IsMatch(domain.Trim());

    public static bool BeHttpsOrHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true;
        return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
                || uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase));
    }

    public static bool BeHttpsWebhookUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
                || (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) && uri.IsLoopback));
    }
}

public sealed class ChangeSubscriptionPlanRequestValidator : AbstractValidator<ChangeSubscriptionPlanRequest>
{
    public ChangeSubscriptionPlanRequestValidator()
    {
        RuleFor(x => x.TargetPlanId).NotEmpty();
        RuleFor(x => x.BillingCycle).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public sealed class CreateManualInvoiceRequestValidator : AbstractValidator<CreateManualInvoiceRequest>
{
    public CreateManualInvoiceRequestValidator()
    {
        RuleFor(x => x.PlanNameSnapshot).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SubtotalAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.TaxAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().MaximumLength(8);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
    }
}

public sealed class PayInvoiceRequestValidator : AbstractValidator<PayInvoiceRequest>
{
    public PayInvoiceRequestValidator()
    {
        RuleFor(x => x.PaymentReference).NotEmpty().MaximumLength(120);
    }
}

public sealed class RecordUsageMetricRequestValidator : AbstractValidator<RecordUsageMetricRequest>
{
    public RecordUsageMetricRequestValidator()
    {
        RuleFor(x => x.MetricType).IsInEnum();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class AddCustomDomainRequestValidator : AbstractValidator<AddCustomDomainRequest>
{
    public AddCustomDomainRequestValidator()
    {
        RuleFor(x => x.DomainName)
            .NotEmpty()
            .Must(SaasValidationHelpers.BeValidDomain)
            .WithMessage("DomainName must be a valid fully qualified hostname (e.g. erp.college.edu).");
        RuleFor(x => x.VerificationMethod).NotEmpty().MaximumLength(32);
    }
}

public sealed class UpdateWhiteLabelRequestValidator : AbstractValidator<UpdateWhiteLabelRequest>
{
    public UpdateWhiteLabelRequestValidator()
    {
        RuleFor(x => x.BrandDisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.CustomPortalTitle).NotEmpty().MaximumLength(140);
        RuleFor(x => x.CustomEmailFromName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.LoginBackgroundUrl).Must(SaasValidationHelpers.BeHttpsOrHttpUrl);
        RuleFor(x => x.FaviconUrl).Must(SaasValidationHelpers.BeHttpsOrHttpUrl);
        RuleFor(x => x.CustomSupportUrl).Must(SaasValidationHelpers.BeHttpsOrHttpUrl);
        RuleFor(x => x.CustomTermsUrl).Must(SaasValidationHelpers.BeHttpsOrHttpUrl);
        RuleFor(x => x.CustomPrivacyUrl).Must(SaasValidationHelpers.BeHttpsOrHttpUrl);
    }
}

public sealed class UpsertTenantIntegrationRequestValidator : AbstractValidator<UpsertTenantIntegrationRequest>
{
    public UpsertTenantIntegrationRequestValidator()
    {
        RuleFor(x => x.ProviderKey).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(64);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.EndpointUrl).Must(SaasValidationHelpers.BeHttpsOrHttpUrl);
    }
}

public sealed class UpsertWebhookRequestValidator : AbstractValidator<UpsertWebhookRequest>
{
    public UpsertWebhookRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.TargetUrl)
            .NotEmpty()
            .Must(SaasValidationHelpers.BeHttpsWebhookUrl)
            .WithMessage("Webhook target URL must use HTTPS (or loopback HTTP for local testing).");
        RuleFor(x => x.EventsCsv).NotEmpty().MaximumLength(500);
        RuleFor(x => x.MaxRetries).InclusiveBetween(1, 10);
    }
}

public sealed class CreateApiKeyRequestValidator : AbstractValidator<CreateApiKeyRequest>
{
    public CreateApiKeyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.ScopesCsv).NotEmpty().MaximumLength(400);
        RuleFor(x => x.RateLimitPerMinute).InclusiveBetween(10, 10000);
        RuleFor(x => x.ExpiresInDays).InclusiveBetween(1, 1095).When(x => x.ExpiresInDays.HasValue);
    }
}

public sealed class UpdateMaintenanceModeRequestValidator : AbstractValidator<UpdateMaintenanceModeRequest>
{
    public UpdateMaintenanceModeRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Message).NotEmpty().MaximumLength(1200);
    }
}

public sealed class UpsertPlatformAnnouncementRequestValidator : AbstractValidator<UpsertPlatformAnnouncementRequest>
{
    public UpsertPlatformAnnouncementRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Message).NotEmpty().MaximumLength(1500);
        RuleFor(x => x.Severity).IsInEnum();
        RuleFor(x => x.ActionUrl).Must(SaasValidationHelpers.BeHttpsOrHttpUrl);
    }
}

public sealed class UpsertPlatformFeatureFlagRequestValidator : AbstractValidator<UpsertPlatformFeatureFlagRequest>
{
    public UpsertPlatformFeatureFlagRequestValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(400);
        RuleFor(x => x.RolloutPercentage).InclusiveBetween(0, 100);
    }
}

public sealed class CreateSaasTicketRequestValidator : AbstractValidator<CreateSaasTicketRequest>
{
    public CreateSaasTicketRequestValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.InitialMessage).NotEmpty().MaximumLength(4000);
    }
}

public sealed class CreateOffboardingRequestValidator : AbstractValidator<CreateOffboardingRequest>
{
    public CreateOffboardingRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.GracePeriodDays).InclusiveBetween(1, 90);
    }
}
