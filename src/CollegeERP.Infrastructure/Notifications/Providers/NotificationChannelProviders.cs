using System.Net;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Domain.Notifications;
using Microsoft.Extensions.Logging;

namespace CollegeERP.Infrastructure.Notifications.Providers;

internal sealed class NullRealTimeNotificationPublisher : IRealTimeNotificationPublisher
{
    public Task PublishToUserAsync(Guid tenantId, Guid userId, NotificationMessageDto message, int unreadCount, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task PublishToTenantAsync(Guid tenantId, NotificationMessageDto message, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

internal sealed class InAppNotificationProvider(
    ILogger<InAppNotificationProvider> logger) : INotificationChannelProvider
{
    public NotificationChannel Channel => NotificationChannel.InApp;

    public Task<ChannelDeliveryResult> SendAsync(
        NotificationMessage message,
        TenantChannelConfiguration? channelConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (channelConfiguration is { IsEnabled: false })
        {
            return Task.FromResult(new ChannelDeliveryResult(false, null, "InApp notification channel is disabled for this tenant."));
        }

        if (message.RecipientAddress.StartsWith("fail://", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new ChannelDeliveryResult(false, null, $"Simulated transport rejection for '{message.RecipientAddress}'."));
        }

        var id = $"INAPP-{message.Id:N}"[..16];
        logger.LogInformation("Delivered InApp notification {MessageId} to {Recipient}.", message.Id, message.RecipientAddress);
        return Task.FromResult(new ChannelDeliveryResult(true, id, null));
    }
}

internal sealed class EmailNotificationProvider(
    IEmailSenderService emailSender,
    ILogger<EmailNotificationProvider> logger) : INotificationChannelProvider
{
    public NotificationChannel Channel => NotificationChannel.Email;

    public async Task<ChannelDeliveryResult> SendAsync(
        NotificationMessage message,
        TenantChannelConfiguration? channelConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (channelConfiguration is { IsEnabled: false })
        {
            return new ChannelDeliveryResult(false, null, "Email channel is disabled for this tenant.");
        }

        if (message.RecipientAddress.StartsWith("fail://", StringComparison.OrdinalIgnoreCase) ||
            !message.RecipientAddress.Contains('@'))
        {
            return new ChannelDeliveryResult(false, null, $"Invalid or bouncing email destination '{message.RecipientAddress}'.");
        }

        try
        {
            var htmlBody = $"<p>{WebUtility.HtmlEncode(message.Body).Replace("\n", "<br/>", StringComparison.Ordinal)}</p>";
            await emailSender.SendEmailAsync(
                message.RecipientAddress,
                message.Subject,
                htmlBody,
                message.Body,
                cancellationToken);

            var id = $"SMTP-{message.Id:N}"[..16];
            logger.LogInformation("Dispatched Email notification {MessageId} to {Recipient} via {Provider}.",
                message.Id, message.RecipientAddress, channelConfiguration?.ProviderName ?? "DefaultSmtp");
            return new ChannelDeliveryResult(true, id, null);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "SMTP delivery failed for Email notification {MessageId} to {Recipient}.",
                message.Id, message.RecipientAddress);
            return new ChannelDeliveryResult(false, null, ex.Message);
        }
    }
}

internal sealed class SmsNotificationProvider(
    ILogger<SmsNotificationProvider> logger) : INotificationChannelProvider
{
    public NotificationChannel Channel => NotificationChannel.Sms;

    public Task<ChannelDeliveryResult> SendAsync(
        NotificationMessage message,
        TenantChannelConfiguration? channelConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (channelConfiguration is { IsEnabled: false })
        {
            return Task.FromResult(new ChannelDeliveryResult(false, null, "SMS channel is disabled for this tenant."));
        }

        if (message.RecipientAddress.StartsWith("fail://", StringComparison.OrdinalIgnoreCase) ||
            message.RecipientAddress.Trim().Length < 5)
        {
            return Task.FromResult(new ChannelDeliveryResult(false, null, $"Invalid or unreachable SMS destination '{message.RecipientAddress}'."));
        }

        var id = $"SMS-{message.Id:N}"[..16];
        logger.LogInformation("Dispatched SMS notification {MessageId} to {Recipient}.", message.Id, message.RecipientAddress);
        return Task.FromResult(new ChannelDeliveryResult(true, id, null));
    }
}

internal sealed class PushNotificationProvider(
    ILogger<PushNotificationProvider> logger) : INotificationChannelProvider
{
    public NotificationChannel Channel => NotificationChannel.Push;

    public Task<ChannelDeliveryResult> SendAsync(
        NotificationMessage message,
        TenantChannelConfiguration? channelConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (channelConfiguration is { IsEnabled: false })
        {
            return Task.FromResult(new ChannelDeliveryResult(false, null, "Push channel is disabled for this tenant."));
        }

        if (message.RecipientAddress.StartsWith("fail://", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new ChannelDeliveryResult(false, null, $"Device push token rejected for '{message.RecipientAddress}'."));
        }

        var id = $"PUSH-{message.Id:N}"[..16];
        logger.LogInformation("Dispatched Push notification {MessageId} to {Recipient}.", message.Id, message.RecipientAddress);
        return Task.FromResult(new ChannelDeliveryResult(true, id, null));
    }
}

internal sealed class WhatsAppNotificationProvider(
    ILogger<WhatsAppNotificationProvider> logger) : INotificationChannelProvider
{
    public NotificationChannel Channel => NotificationChannel.WhatsApp;

    public Task<ChannelDeliveryResult> SendAsync(
        NotificationMessage message,
        TenantChannelConfiguration? channelConfiguration,
        CancellationToken cancellationToken = default)
    {
        if (channelConfiguration is null || !channelConfiguration.IsEnabled || !channelConfiguration.IsAuthorized)
        {
            return Task.FromResult(new ChannelDeliveryResult(
                false,
                null,
                "WhatsApp Business integration is not authorized/enabled for this tenant."));
        }

        if (message.RecipientAddress.StartsWith("fail://", StringComparison.OrdinalIgnoreCase) ||
            message.RecipientAddress.Trim().Length < 5)
        {
            return Task.FromResult(new ChannelDeliveryResult(false, null, $"WhatsApp delivery failed for '{message.RecipientAddress}'."));
        }

        var id = $"WA-{message.Id:N}"[..16];
        logger.LogInformation("Dispatched authorized WhatsApp notification {MessageId} to {Recipient}.", message.Id, message.RecipientAddress);
        return Task.FromResult(new ChannelDeliveryResult(true, id, null));
    }
}
