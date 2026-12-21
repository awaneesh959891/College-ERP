using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Domain.Identity;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Api.Middleware;

public sealed class MaintenanceModeMiddleware(RequestDelegate next)
{
    private static readonly string[] BypassPrefixes =
    [
        "/api/v1/auth",
        "/api/v1/system",
        "/api/v1/saas/platform/maintenance",
        "/alive",
        "/health",
        "/scalar",
        "/openapi",
        "/hubs"
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (ShouldBypass(path))
        {
            await next(context);
            return;
        }

        if (context.User?.Identity?.IsAuthenticated == true
            && context.User.HasClaim("perm", Permissions.SaasPlatform.PlatformManage))
        {
            await next(context);
            return;
        }

        var dbContext = context.RequestServices.GetRequiredService<CollegeErpDbContext>();
        var clock = context.RequestServices.GetRequiredService<IDateTimeProvider>();
        var now = clock.UtcNow;

        var config = await dbContext.PlatformMaintenanceConfigurations
            .AsNoTracking()
            .FirstOrDefaultAsync(context.RequestAborted);

        if (config is null || !config.IsActiveAt(now))
        {
            await next(context);
            return;
        }

        if (!string.IsNullOrWhiteSpace(config.AllowedIpAddressesCsv))
        {
            var callerIp = context.Connection.RemoteIpAddress?.ToString();
            var allowedIps = config.AllowedIpAddressesCsv
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (!string.IsNullOrWhiteSpace(callerIp) && allowedIps.Contains(callerIp, StringComparer.OrdinalIgnoreCase))
            {
                await next(context);
                return;
            }
        }

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.ContentType = "application/problem+json";
        context.Response.Headers.RetryAfter = "300";

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = config.Title,
            Detail = config.Message,
            Type = "https://collegeerp.local/problems/maintenance-mode",
            Instance = path
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }

    private static bool ShouldBypass(string path)
    {
        foreach (var prefix in BypassPrefixes)
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
