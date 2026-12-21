namespace CollegeERP.Application.Identity.Dtos;

public sealed record BootstrapStatusDto(bool RequiresBootstrap);

public sealed record BootstrapAdminRequest(
    string Email,
    string FirstName,
    string LastName,
    string Password);

public sealed record LoginRequest(
    string Email,
    string Password,
    bool RememberMe = false);

public sealed record CurrentUserDto(
    Guid Id,
    Guid? TenantId,
    string Email,
    string FirstName,
    string LastName,
    string DisplayName,
    string? PhoneNumber,
    string? JobTitle,
    string TimeZone,
    string Locale,
    bool EmailConfirmed,
    bool MfaEnabled,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    Guid? ActiveSessionId);

public sealed record LoginResultDto(
    bool Succeeded,
    bool RequiresMfa,
    bool IsLockedOut,
    bool RequiresEmailConfirmation,
    CurrentUserDto? User,
    DateTimeOffset? LockoutEndUtc,
    string? Message);

public sealed record MfaVerifyRequest(
    string Code,
    bool UseRecoveryCode = false,
    bool RememberMachine = false);

public sealed record AcceptInvitationRequest(
    string Token,
    string FirstName,
    string LastName,
    string Password);

public sealed record VerifyEmailRequest(
    Guid UserId,
    string Token);

public sealed record ResendVerificationRequest(string Email);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(
    string Email,
    string Token,
    string NewPassword);

public sealed record ExternalProviderDto(
    string Scheme,
    string DisplayName);
