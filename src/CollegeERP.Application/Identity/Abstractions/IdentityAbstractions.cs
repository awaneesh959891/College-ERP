using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.System.Dtos;

namespace CollegeERP.Application.Identity.Abstractions;

public interface IAuthService
{
    Task<BootstrapStatusDto> GetBootstrapStatusAsync(CancellationToken cancellationToken = default);
    Task<CurrentUserDto> BootstrapSuperAdminAsync(BootstrapAdminRequest request, CancellationToken cancellationToken = default);
    Task<LoginResultDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<LoginResultDto> VerifyMfaAsync(MfaVerifyRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync(CancellationToken cancellationToken = default);
    Task<CurrentUserDto?> GetCurrentUserAsync(CancellationToken cancellationToken = default);
    Task AcceptInvitationAsync(AcceptInvitationRequest request, CancellationToken cancellationToken = default);
    Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default);
    Task ResendVerificationAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    IReadOnlyCollection<ExternalProviderDto> GetExternalProviders();
}

public interface IProfileService
{
    Task<CurrentUserDto> GetProfileAsync(CancellationToken cancellationToken = default);
    Task<CurrentUserDto> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<MfaSetupDto> GetMfaSetupAsync(bool resetKey = false, CancellationToken cancellationToken = default);
    Task<MfaRecoveryCodesDto> EnableMfaAsync(EnableMfaRequest request, CancellationToken cancellationToken = default);
    Task DisableMfaAsync(DisableMfaRequest request, CancellationToken cancellationToken = default);
    Task<MfaRecoveryCodesDto> RegenerateRecoveryCodesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserSessionDto>> GetActiveSessionsAsync(CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task RevokeOtherSessionsAsync(CancellationToken cancellationToken = default);
    Task<PagedResponse<LoginHistoryDto>> GetMyLoginHistoryAsync(LoginHistoryFilterRequest request, CancellationToken cancellationToken = default);
}

public interface IRoleManagementService
{
    Task<PagedResponse<RoleDto>> GetRolesAsync(PagedRequest request, CancellationToken cancellationToken = default);
    Task<RoleDetailDto> GetRoleByIdAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<RoleDetailDto> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken = default);
    Task<RoleDetailDto> UpdateRoleAsync(Guid roleId, UpdateRoleRequest request, CancellationToken cancellationToken = default);
    Task DeleteRoleAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<PermissionGroupDto>> GetPermissionCatalogAsync(CancellationToken cancellationToken = default);
    Task<RoleDetailDto> AssignPermissionsAsync(Guid roleId, AssignRolePermissionsRequest request, CancellationToken cancellationToken = default);
}

public interface IUserManagementService
{
    Task<PagedResponse<UserListItemDto>> GetUsersAsync(UserFilterRequest request, CancellationToken cancellationToken = default);
    Task<UserDetailDto> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<InvitationDto> InviteUserAsync(InviteUserRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<InvitationDto>> GetInvitationsAsync(PagedRequest request, CancellationToken cancellationToken = default);
    Task RevokeInvitationAsync(Guid invitationId, CancellationToken cancellationToken = default);
    Task<UserDetailDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDetailDto> AssignRolesAsync(Guid userId, AssignUserRolesRequest request, CancellationToken cancellationToken = default);
    Task<UserDetailDto> SetLockoutAsync(Guid userId, LockUserRequest request, CancellationToken cancellationToken = default);
    Task RevokeUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface ISecurityAuditService
{
    Task<PagedResponse<LoginHistoryDto>> GetLoginHistoryAsync(LoginHistoryFilterRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<AuditLogDto>> GetSecurityAuditLogsAsync(PagedRequest request, CancellationToken cancellationToken = default);
}

public interface IEmailSenderService
{
    Task SendEmailAsync(string toEmail, string subject, string htmlBody, string plainTextBody, CancellationToken cancellationToken = default);
}

public interface ISecurityAuditLogger
{
    Task LogAsync(string action, string entityName, string entityId, object? metadata = null, Guid? tenantId = null, string? actorOverride = null, CancellationToken cancellationToken = default);
}
