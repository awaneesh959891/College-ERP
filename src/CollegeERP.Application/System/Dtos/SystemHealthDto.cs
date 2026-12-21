namespace CollegeERP.Application.System.Dtos;

public sealed record DependencyHealthDto(
    string Name,
    string Status,
    double DurationMs,
    string? Description);

public sealed record SystemHealthDto(
    string OverallStatus,
    double TotalDurationMs,
    DateTimeOffset CheckedAtUtc,
    IReadOnlyCollection<DependencyHealthDto> Checks);
