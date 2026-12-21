using CollegeERP.Application.Abstractions;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Worker.Workers;

public sealed class OutboxProcessorWorker(
    IServiceScopeFactory scopeFactory,
    ITenantExecutionScope tenantExecutionScope,
    IDateTimeProvider dateTimeProvider,
    IConfiguration configuration,
    ILogger<OutboxProcessorWorker> logger) : BackgroundService
{
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollingIntervalSeconds = Math.Max(5, configuration.GetValue("Worker:OutboxPollingIntervalSeconds", 15));
        logger.LogInformation("OutboxProcessorWorker started with polling interval {IntervalSeconds}s.", pollingIntervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(pollingIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "OutboxProcessorWorker encountered a transient error while polling outbox messages.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        logger.LogInformation("OutboxProcessorWorker stopped.");
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();

        if (!await dbContext.Database.CanConnectAsync(cancellationToken))
        {
            logger.LogDebug("Database is currently unreachable; skipping outbox poll cycle.");
            return;
        }

        var pending = await dbContext.OutboxMessages
            .Where(x => x.ProcessedAtUtc == null)
            .OrderBy(x => x.OccurredAtUtc)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return;
        }

        var processedAt = dateTimeProvider.UtcNow;
        foreach (var message in pending)
        {
            using var _ = message.TenantId.HasValue
                ? tenantExecutionScope.BeginTenantScope(message.TenantId.Value)
                : tenantExecutionScope.BeginPlatformScope();

            logger.LogInformation(
                "Dispatching outbox event {EventId} of type {EventType} under scope {TenantScope}.",
                message.Id,
                message.Type,
                message.TenantId?.ToString() ?? "platform");
            message.MarkProcessed(processedAt);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
