namespace CollegeERP.Infrastructure.Finance.Configuration;

public sealed class PaymentGatewayOptions
{
    public const string SectionName = "Payments";

    public string DefaultProvider { get; set; } = "HostedCheckout";
    public string CheckoutBaseUrl { get; set; } = "http://localhost:4200/finance/operations";
    public string WebhookSecret { get; set; } = string.Empty;
    public int WebhookToleranceSeconds { get; set; } = 300;
}
