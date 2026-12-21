using CollegeERP.Domain.Modules;

namespace CollegeERP.Application.System.Dtos;

public sealed record DatabaseStatusDto(
    bool IsConnected,
    string Provider,
    double LatencyMs,
    string Status);

public sealed record SystemStatusDto(
    string ServiceName,
    string Version,
    string ApiVersion,
    string Environment,
    string OverallStatus,
    DateTimeOffset ServerTimeUtc,
    long UptimeSeconds,
    string RuntimeVersion,
    DatabaseStatusDto Database,
    IReadOnlyCollection<ModuleDescriptor> Modules);
