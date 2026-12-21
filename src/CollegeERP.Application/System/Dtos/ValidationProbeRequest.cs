namespace CollegeERP.Application.System.Dtos;

public sealed record ValidationProbeRequest(
    string CorrelationTag,
    string SampleEmail,
    int Priority);

public sealed record ValidationProbeResponse(
    bool Validated,
    string CorrelationTag,
    string SampleEmail,
    int Priority,
    DateTimeOffset ProcessedAtUtc,
    string ApiVersion);
