namespace CollegeERP.Application.Identity.Dtos;

public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? JobTitle,
    string TimeZone,
    string Locale);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public sealed record MfaSetupDto(
    string SharedKey,
    string FormattedKey,
    string AuthenticatorUri,
    bool MfaEnabled);

public sealed record EnableMfaRequest(string VerificationCode);

public sealed record MfaRecoveryCodesDto(IReadOnlyCollection<string> RecoveryCodes);

public sealed record DisableMfaRequest(string CurrentPassword);

public sealed record UserSessionDto(
    Guid Id,
    string DeviceName,
    string UserAgent,
    string IpAddress,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastActivityAtUtc,
    DateTimeOffset ExpiresAtUtc,
    bool IsCurrentSession);

public sealed record LoginHistoryDto(
    Guid Id,
    Guid? UserId,
    Guid? TenantId,
    string Email,
    bool Succeeded,
    string? FailureReason,
    string IpAddress,
    string UserAgent,
    bool IsSuspicious,
    string? SuspiciousReason,
    string? CorrelationId,
    DateTimeOffset OccurredAtUtc);
