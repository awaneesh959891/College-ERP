using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Reporting.Abstractions;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Worker.Workers;

public sealed class ScheduledReportsWorker(
    IServiceScopeFactory scopeFactory,
    ITenantExecutionScope tenantExecutionScope,
    IConfiguration configuration,
    ILogger<ScheduledReportsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = Math.Max(15, configuration.GetValue("Worker:ReportingPollingIntervalSeconds", 30));
        logger.LogInformation("ScheduledReportsWorker started with polling interval {IntervalSeconds}s.", intervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
                if (await dbContext.Database.CanConnectAsync(stoppingToken))
                {
                    var reportingService = scope.ServiceProvider.GetRequiredService<IReportingService>();
                    var tenantIds = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
                        .Where(c => !c.IsDeleted)
                        .Select(c => c.Id)
                        .ToListAsync(stoppingToken);

                    foreach (var tenantId in tenantIds)
                    {
                        using var _ = tenantExecutionScope.BeginTenantScope(tenantId);
                        var summary = await reportingService.ProcessPendingReportQueueAsync(tenantId, 25, stoppingToken);
                        if (summary.QueuedRunsProcessed > 0 || summary.DueSchedulesExecuted > 0)
                        {
                            logger.LogInformation(
                                "Tenant {TenantId} reporting batch processed: {QueuedRuns} background run(s), {Schedules} schedule(s), {Failed} failure(s).",
                                tenantId, summary.QueuedRunsProcessed, summary.DueSchedulesExecuted, summary.FailedCount);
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
                logger.LogError(ex, "ScheduledReportsWorker encountered an error while processing report queues.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
