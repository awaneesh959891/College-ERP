import { HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@core/http/http-context.tokens';
import { PagedRequest, PagedResponse } from '@core/models/pagination.model';
import { AuditLog } from '@core/models/system-status.model';
import { ApiClientService } from '@core/services/api-client.service';
import {
  CreateRoleRequest,
  InviteUserRequest,
  LoginHistoryEntry,
  PermissionGroup,
  RoleDetail,
  RoleSummary,
  UpdateRoleRequest,
  UpdateUserRequest,
  UserDetail,
  UserInvitation,
  UserListItem
} from './auth.models';

@Injectable({ providedIn: 'root' })
export class IamApiService {
  private readonly api = inject(ApiClientService);

  // Roles & Permissions
  getRoles(request: PagedRequest): Observable<PagedResponse<RoleSummary>> {
    return this.api.getPaged<RoleSummary>('/roles', request);
  }

  getRole(roleId: string): Observable<RoleDetail> {
    return this.api.get<RoleDetail>(`/roles/${roleId}`);
  }

  createRole(payload: CreateRoleRequest): Observable<RoleDetail> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<RoleDetail, CreateRoleRequest>('/roles', payload, { context });
  }

  updateRole(roleId: string, payload: UpdateRoleRequest): Observable<RoleDetail> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.put<RoleDetail, UpdateRoleRequest>(`/roles/${roleId}`, payload, { context });
  }

  deleteRole(roleId: string): Observable<void> {
    return this.api.delete<void>(`/roles/${roleId}`);
  }

  getPermissionCatalog(): Observable<PermissionGroup[]> {
    return this.api.get<PermissionGroup[]>('/roles/permissions');
  }

  assignRolePermissions(roleId: string, permissionCodes: string[]): Observable<RoleDetail> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.put<RoleDetail, { permissionCodes: string[] }>(
      `/roles/${roleId}/permissions`,
      { permissionCodes },
      { context }
    );
  }

  // Users & Invitations
  getUsers(
    request: PagedRequest,
    filters?: { roleId?: string; isActive?: boolean; isLockedOut?: boolean }
  ): Observable<PagedResponse<UserListItem>> {
    return this.api.getPaged<UserListItem>('/users', request, { params: filters });
  }

  getUser(userId: string): Observable<UserDetail> {
    return this.api.get<UserDetail>(`/users/${userId}`);
  }

  updateUser(userId: string, payload: UpdateUserRequest): Observable<UserDetail> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.put<UserDetail, UpdateUserRequest>(`/users/${userId}`, payload, { context });
  }

  assignUserRoles(userId: string, roleIds: string[]): Observable<UserDetail> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.put<UserDetail, { roleIds: string[] }>(`/users/${userId}/roles`, { roleIds }, { context });
  }

  setUserLockout(userId: string, lock: boolean, reason?: string): Observable<UserDetail> {
    return this.api.post<UserDetail, { lock: boolean; reason?: string }>(
      `/users/${userId}/lockout`,
      { lock, reason }
    );
  }

  revokeUserSessions(userId: string): Observable<void> {
    return this.api.post<void, Record<string, never>>(`/users/${userId}/revoke-sessions`, {});
  }

  getInvitations(request: PagedRequest): Observable<PagedResponse<UserInvitation>> {
    return this.api.getPaged<UserInvitation>('/users/invitations', request);
  }

  inviteUser(payload: InviteUserRequest): Observable<UserInvitation> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<UserInvitation, InviteUserRequest>('/users/invitations', payload, { context });
  }

  revokeInvitation(invitationId: string): Observable<void> {
    return this.api.delete<void>(`/users/invitations/${invitationId}`);
  }

  // Security Audit
  getLoginHistory(
    request: PagedRequest,
    filters?: { succeeded?: boolean; suspiciousOnly?: boolean }
  ): Observable<PagedResponse<LoginHistoryEntry>> {
    return this.api.getPaged<LoginHistoryEntry>('/security/login-history', request, { params: filters });
  }

  getSecurityAuditLogs(request: PagedRequest): Observable<PagedResponse<AuditLog>> {
    return this.api.getPaged<AuditLog>('/security/audit-logs', request);
  }
}
