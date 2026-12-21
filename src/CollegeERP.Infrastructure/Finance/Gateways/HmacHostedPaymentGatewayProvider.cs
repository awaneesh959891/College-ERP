using System.Security.Cryptography;
using System.Text;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Finance.Abstractions;
using CollegeERP.Infrastructure.Finance.Configuration;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Finance.Gateways;

internal sealed class HmacHostedPaymentGatewayProvider(
    IOptions<PaymentGatewayOptions> optionsAccessor,
    IDateTimeProvider dateTimeProvider) : IPaymentGatewayProvider
{
    private readonly PaymentGatewayOptions _options = optionsAccessor.Value;

    public string ProviderName => "HostedCheckout";

    public Task<GatewayCheckoutResponse> CreateCheckoutSessionAsync(
        GatewayCheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var orderId = $"ORD-{request.PaymentNumber}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var expiresAt = dateTimeProvider.UtcNow.AddMinutes(30);
        var returnPart = string.IsNullOrWhiteSpace(request.ReturnUrl)
            ? _options.CheckoutBaseUrl
            : request.ReturnUrl.Trim();
        var separator = returnPart.Contains('?') ? "&" : "?";
        var checkoutUrl = $"{returnPart}{separator}checkoutOrder={Uri.EscapeDataString(orderId)}&payment={Uri.EscapeDataString(request.PaymentNumber)}&amount={request.Amount:0.00}&currency={Uri.EscapeDataString(request.CurrencyCode)}";

        return Task.FromResult(new GatewayCheckoutResponse(
            ProviderName,
            orderId,
            checkoutUrl,
            expiresAt));
    }

    public bool VerifyWebhookSignature(string rawPayload, string? signatureHeader, string? timestampHeader)
    {
        var secret = _options.WebhookSecret;
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(signatureHeader))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(timestampHeader))
        {
            if (!long.TryParse(timestampHeader.Trim(), out var unixSeconds))
            {
                return false;
            }

            var ageSeconds = Math.Abs(dateTimeProvider.UtcNow.ToUnixTimeSeconds() - unixSeconds);
            if (_options.WebhookToleranceSeconds > 0 && ageSeconds > _options.WebhookToleranceSeconds)
            {
                return false;
            }
        }

        var normalizedSignature = signatureHeader.Trim();
        if (normalizedSignature.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            normalizedSignature = normalizedSignature["sha256=".Length..];
        }

        byte[] providedBytes;
        try
        {
            providedBytes = Convert.FromHexString(normalizedSignature);
        }
        catch (FormatException)
        {
            return false;
        }

        var signedPayload = string.IsNullOrWhiteSpace(timestampHeader)
            ? rawPayload
            : $"{timestampHeader.Trim()}.{rawPayload}";

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var computedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));

        return CryptographicOperations.FixedTimeEquals(providedBytes, computedBytes);
    }

    public Task<GatewayRefundResponse> IssueRefundAsync(
        GatewayRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        var refundRef = $"RFD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        return Task.FromResult(new GatewayRefundResponse(true, refundRef));
    }

    public Task<GatewaySettlementInfo> FetchSettlementStatusAsync(
        string providerOrderId,
        decimal expectedAmount,
        string expectedStatus,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new GatewaySettlementInfo(
            providerOrderId,
            $"TXN-{providerOrderId}",
            expectedStatus,
            expectedAmount,
            dateTimeProvider.UtcNow));
    }
}

internal sealed class PaymentGatewayResolver(
    IEnumerable<IPaymentGatewayProvider> providers,
    IOptions<PaymentGatewayOptions> optionsAccessor) : IPaymentGatewayResolver
{
    public IPaymentGatewayProvider Resolve(string? providerName = null)
    {
        var target = string.IsNullOrWhiteSpace(providerName)
            ? optionsAccessor.Value.DefaultProvider
            : providerName.Trim();

        return providers.FirstOrDefault(p => string.Equals(p.ProviderName, target, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException("PaymentGatewayProvider", target);
    }
}
