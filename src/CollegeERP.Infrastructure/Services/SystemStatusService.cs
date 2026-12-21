using System.Diagnostics;
using System.Runtime.InteropServices;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Infrastructure.Configuration;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Services;

public sealed class SystemStatusService(
    CollegeErpDbContext dbContext,
    HealthCheckService healthCheckService,
    IModuleRegistry moduleRegistry,
    IDateTimeProvider dateTimeProvider,
    IHostEnvironment hostEnvironment,
    IOptions<PlatformOptions> platformOptions,
    ILogger<SystemStatusService> logger) : ISystemStatusService
{
    private static readonly DateTimeOffset ProcessStartTimeUtc = DateTimeOffset.UtcNow;

    public async Task<SystemStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var dbStatus = await ProbeDatabaseAsync(cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var uptimeSeconds = Math.Max(0, (long)(now - ProcessStartTimeUtc).TotalSeconds);
        var options = platformOptions.Value;

        var overallStatus = dbStatus.IsConnected ? "Healthy" : "Degraded";

        return new SystemStatusDto(
            ServiceName: options.ServiceName,
            Version: options.Version,
            ApiVersion: "v1",
            Environment: hostEnvironment.EnvironmentName,
            OverallStatus: overallStatus,
            ServerTimeUtc: now,
            UptimeSeconds: uptimeSeconds,
            RuntimeVersion: RuntimeInformation.FrameworkDescription,
            Database: dbStatus,
            Modules: moduleRegistry.GetRegisteredModules());
    }

    public async Task<SystemHealthDto> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);

        var checks = report.Entries
            .Select(entry => new DependencyHealthDto(
                Name: entry.Key,
                Status: entry.Value.Status.ToString(),
                DurationMs: Math.Round(entry.Value.Duration.TotalMilliseconds, 2),
                Description: entry.Value.Description ?? entry.Value.Exception?.Message))
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList()
            .AsReadOnly();

        return new SystemHealthDto(
            OverallStatus: report.Status.ToString(),
            TotalDurationMs: Math.Round(report.TotalDuration.TotalMilliseconds, 2),
            CheckedAtUtc: dateTimeProvider.UtcNow,
            Checks: checks);
    }

    public async Task<PagedResponse<AuditLogDto>> GetAuditLogsAsync(
        PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(x =>
                x.ActorId.Contains(term) ||
                x.Action.Contains(term) ||
                x.EntityName.Contains(term) ||
                x.EntityId.Contains(term) ||
                (x.CorrelationId != null && x.CorrelationId.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var descending = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() switch
        {
            "actorid" => descending ? query.OrderByDescending(x => x.ActorId) : query.OrderBy(x => x.ActorId),
            "action" => descending ? query.OrderByDescending(x => x.Action) : query.OrderBy(x => x.Action),
            "entityname" => descending ? query.OrderByDescending(x => x.EntityName) : query.OrderBy(x => x.EntityName),
            _ => descending ? query.OrderByDescending(x => x.OccurredAtUtc) : query.OrderBy(x => x.OccurredAtUtc)
        };

        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new AuditLogDto(
                x.Id,
                x.TenantId,
                x.ActorId,
                x.Action,
                x.EntityName,
                x.EntityId,
                x.CorrelationId,
                x.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResponse<AuditLogDto>(items, request.PageNumber, request.PageSize, totalCount);
    }

    private async Task<DatabaseStatusDto> ProbeDatabaseAsync(CancellationToken cancellationToken)
    {
        var provider = dbContext.Database.ProviderName ?? "Unknown";
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(2));

            var connected = await dbContext.Database.CanConnectAsync(timeoutCts.Token);
            stopwatch.Stop();

            return new DatabaseStatusDto(
                IsConnected: connected,
                Provider: provider,
                LatencyMs: Math.Round(stopwatch.Elapsed.TotalMilliseconds, 2),
                Status: connected ? "Connected" : "Unreachable");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            logger.LogWarning(ex, "Database connectivity probe failed during system status check.");

            return new DatabaseStatusDto(
                IsConnected: false,
                Provider: provider,
                LatencyMs: Math.Round(stopwatch.Elapsed.TotalMilliseconds, 2),
                Status: "Unreachable");
        }
    }
}
