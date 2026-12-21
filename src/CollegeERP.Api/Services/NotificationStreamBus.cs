using System.Collections.Concurrent;
using System.Threading.Channels;
using CollegeERP.Api.Hubs;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Notifications.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace CollegeERP.Api.Services;

public sealed record LiveNotificationStreamEvent(NotificationMessageDto Message, int UnreadCount);

public sealed class NotificationStreamBus
{
    private readonly ConcurrentDictionary<Guid, Channel<LiveNotificationStreamEvent>> _userChannels = new();
    private readonly ConcurrentDictionary<Guid, List<Channel<LiveNotificationStreamEvent>>> _tenantSubscribers = new();

    public ChannelReader<LiveNotificationStreamEvent> SubscribeUser(Guid userId)
    {
        var channel = _userChannels.GetOrAdd(userId, _ => Channel.CreateUnbounded<LiveNotificationStreamEvent>());
        return channel.Reader;
    }

    public ChannelReader<LiveNotificationStreamEvent> SubscribeTenant(Guid tenantId)
    {
        var channel = Channel.CreateUnbounded<LiveNotificationStreamEvent>();
        lock (_tenantSubscribers)
        {
            var list = _tenantSubscribers.GetOrAdd(tenantId, _ => []);
            list.Add(channel);
        }
        return channel.Reader;
    }

    public void PublishUser(Guid userId, NotificationMessageDto message, int unreadCount)
    {
        if (_userChannels.TryGetValue(userId, out var ch))
        {
            ch.Writer.TryWrite(new LiveNotificationStreamEvent(message, unreadCount));
        }
    }

    public void PublishTenant(Guid tenantId, NotificationMessageDto message)
    {
        if (!_tenantSubscribers.TryGetValue(tenantId, out var list))
        {
            return;
        }

        lock (_tenantSubscribers)
        {
            foreach (var ch in list)
            {
                ch.Writer.TryWrite(new LiveNotificationStreamEvent(message, 1));
            }
        }
    }
}

public sealed class SignalRRealTimeNotificationPublisher(
    IHubContext<NotificationHub> hubContext,
    NotificationStreamBus streamBus) : IRealTimeNotificationPublisher
{
    public async Task PublishToUserAsync(
        Guid tenantId,
        Guid userId,
        NotificationMessageDto message,
        int unreadCount,
        CancellationToken cancellationToken = default)
    {
        streamBus.PublishUser(userId, message, unreadCount);
        await hubContext.Clients.Group($"user:{userId}")
            .SendAsync("NotificationReceived", new { message, unreadCount }, cancellationToken);
    }

    public async Task PublishToTenantAsync(
        Guid tenantId,
        NotificationMessageDto message,
        CancellationToken cancellationToken = default)
    {
        streamBus.PublishTenant(tenantId, message);
        await hubContext.Clients.Group($"tenant:{tenantId}")
            .SendAsync("TenantAnnouncementReceived", message, cancellationToken);
    }
}
