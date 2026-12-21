export type RoleScope = 'Platform' | 'Tenant';

export interface BootstrapStatus {
  requiresBootstrap: boolean;
}

export interface BootstrapAdminRequest {
  email: string;
  firstName: string;
  lastName: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
  rememberMe: boolean;
}

export interface CurrentUser {
  id: string;
  tenantId?: string | null;
  email: string;
  firstName: string;
  lastName: string;
  displayName: string;
  phoneNumber?: string | null;
  jobTitle?: string | null;
  timeZone: string;
  locale: string;
  emailConfirmed: boolean;
  mfaEnabled: boolean;
  roles: string[];
  permissions: string[];
  activeSessionId?: string | null;
}

export interface LoginResult {
  succeeded: boolean;
  requiresMfa: boolean;
  isLockedOut: boolean;
  requiresEmailConfirmation: boolean;
  user?: CurrentUser | null;
  lockoutEndUtc?: string | null;
  message?: string | null;
}

export interface MfaVerifyRequest {
  code: string;
  useRecoveryCode: boolean;
  rememberMachine: boolean;
}

export interface AcceptInvitationRequest {
  token: string;
  firstName: string;
  lastName: string;
  password: string;
}

export interface VerifyEmailRequest {
  userId: string;
  token: string;
}

export interface ResetPasswordRequest {
  email: string;
  token: string;
  newPassword: string;
}

export interface ExternalProvider {
  scheme: string;
  displayName: string;
}

export interface UpdateProfileRequest {
  firstName: string;
  lastName: string;
  phoneNumber?: string | null;
  jobTitle?: string | null;
  timeZone: string;
  locale: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface MfaSetup {
  sharedKey: string;
  formattedKey: string;
  authenticatorUri: string;
  mfaEnabled: boolean;
}

export interface MfaRecoveryCodes {
  recoveryCodes: string[];
}

export interface UserSession {
  id: string;
  deviceName: string;
  userAgent: string;
  ipAddress: string;
  createdAtUtc: string;
  lastActivityAtUtc: string;
  expiresAtUtc: string;
  isCurrentSession: boolean;
}

export interface LoginHistoryEntry {
  id: string;
  userId?: string | null;
  tenantId?: string | null;
  email: string;
  succeeded: boolean;
  failureReason?: string | null;
  ipAddress: string;
  userAgent: string;
  isSuspicious: boolean;
  suspiciousReason?: string | null;
  correlationId?: string | null;
  occurredAtUtc: string;
}

export interface PermissionItem {
  id: string;
  code: string;
  module: string;
  name: string;
  description: string;
  scope: RoleScope;
}

export interface PermissionGroup {
  module: string;
  permissions: PermissionItem[];
}

export interface RoleSummary {
  id: string;
  tenantId?: string | null;
  code: string;
  name: string;
  description: string;
  scope: RoleScope;
  isSystemRole: boolean;
  permissionCount: number;
  userCount: number;
  createdAtUtc: string;
}

export interface RoleDetail {
  id: string;
  tenantId?: string | null;
  code: string;
  name: string;
  description: string;
  scope: RoleScope;
  isSystemRole: boolean;
  permissions: string[];
  createdAtUtc: string;
}

export interface CreateRoleRequest {
  name: string;
  description: string;
  scope: RoleScope;
  permissions?: string[];
}

export interface UpdateRoleRequest {
  name: string;
  description: string;
}

export interface UserListItem {
  id: string;
  tenantId?: string | null;
  email: string;
  firstName: string;
  lastName: string;
  displayName: string;
  jobTitle?: string | null;
  isActive: boolean;
  emailConfirmed: boolean;
  mfaEnabled: boolean;
  isLockedOut: boolean;
  lockoutEndUtc?: string | null;
  lastLoginAtUtc?: string | null;
  roles: string[];
  createdAtUtc: string;
}

export interface UserDetail {
  id: string;
  tenantId?: string | null;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string | null;
  jobTitle?: string | null;
  timeZone: string;
  locale: string;
  isActive: boolean;
  emailConfirmed: boolean;
  mfaEnabled: boolean;
  isLockedOut: boolean;
  lockoutEndUtc?: string | null;
  accessFailedCount: number;
  lastLoginAtUtc?: string | null;
  lastLoginIp?: string | null;
  roleIds: string[];
  roles: string[];
  activeSessionCount: number;
  createdAtUtc: string;
}

export interface InviteUserRequest {
  email: string;
  firstName: string;
  lastName: string;
  roleId: string;
}

export interface UserInvitation {
  id: string;
  tenantId?: string | null;
  email: string;
  firstName: string;
  lastName: string;
  roleId: string;
  roleName: string;
  status: 'Pending' | 'Accepted' | 'Revoked' | 'Expired';
  expiresAtUtc: string;
  acceptedAtUtc?: string | null;
  createdAtUtc: string;
}

export interface UpdateUserRequest {
  firstName: string;
  lastName: string;
  phoneNumber?: string | null;
  jobTitle?: string | null;
  isActive: boolean;
}
