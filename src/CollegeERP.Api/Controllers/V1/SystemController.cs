using Asp.Versioning;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.System.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/system")]
[Produces("application/json", "application/problem+json")]
public sealed class SystemController(
    ISystemStatusService systemStatusService,
    IDateTimeProvider dateTimeProvider) : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType<SystemStatusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SystemStatusDto>> GetStatus(CancellationToken cancellationToken)
    {
        var status = await systemStatusService.GetStatusAsync(cancellationToken);
        return Ok(status);
    }

    [HttpGet("health")]
    [ProducesResponseType<SystemHealthDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<SystemHealthDto>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SystemHealthDto>> GetHealth(CancellationToken cancellationToken)
    {
        var health = await systemStatusService.GetHealthAsync(cancellationToken);
        if (string.Equals(health.OverallStatus, "Unhealthy", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, health);
        }

        return Ok(health);
    }

    [HttpGet("audit-logs")]
    [ProducesResponseType<PagedResponse<AuditLogDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<AuditLogDto>>> GetAuditLogs(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
    {
        var logs = await systemStatusService.GetAuditLogsAsync(request, cancellationToken);
        return Ok(logs);
    }

    [HttpPost("validate-probe")]
    [IgnoreAntiforgeryToken]
    [ProducesResponseType<ValidationProbeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<ValidationProbeResponse> ValidateProbe([FromBody] ValidationProbeRequest request)
    {
        var apiVersion = HttpContext.GetRequestedApiVersion()?.ToString() ?? "1.0";
        return Ok(new ValidationProbeResponse(
            Validated: true,
            CorrelationTag: request.CorrelationTag,
            SampleEmail: request.SampleEmail,
            Priority: request.Priority,
            ProcessedAtUtc: dateTimeProvider.UtcNow,
            ApiVersion: $"v{apiVersion}"));
    }
}
