using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Worker.Workers;

public sealed class NotificationDispatcherWorker(
    IServiceScopeFactory scopeFactory,
    ITenantExecutionScope tenantExecutionScope,
    IConfiguration configuration,
    ILogger<NotificationDispatcherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = Math.Max(10, configuration.GetValue("Worker:NotificationPollingIntervalSeconds", 20));
        logger.LogInformation("NotificationDispatcherWorker started with polling interval {IntervalSeconds}s.", intervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
                if (await dbContext.Database.CanConnectAsync(stoppingToken))
                {
                    var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                    var scheduler = scope.ServiceProvider.GetRequiredService<IBackgroundJobScheduler>();

                    var tenantIds = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
                        .Where(c => !c.IsDeleted)
                        .Select(c => c.Id)
                        .ToListAsync(stoppingToken);

                    await scheduler.ExecuteDueAutomationJobsAsync(null, stoppingToken);

                    foreach (var tenantId in tenantIds)
                    {
                        using var _ = tenantExecutionScope.BeginTenantScope(tenantId);
                        var summary = await notificationService.ProcessPendingQueueAsync(tenantId, 100, stoppingToken);
                        if (summary.ProcessedCount > 0)
                        {
                            logger.LogInformation(
                                "NotificationDispatcherWorker processed {Count} items for tenant {TenantId} ({Delivered} delivered, {Retrying} retrying, {DeadLettered} dead-lettered).",
                                summary.ProcessedCount, tenantId, summary.DeliveredCount, summary.RetryingCount, summary.DeadLetteredCount);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "NotificationDispatcherWorker encountered an error during poll cycle.");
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
    }
}
