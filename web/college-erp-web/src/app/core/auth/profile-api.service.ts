import { HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST } from '@core/http/http-context.tokens';
import { PagedRequest, PagedResponse } from '@core/models/pagination.model';
import { ApiClientService } from '@core/services/api-client.service';
import {
  ChangePasswordRequest,
  CurrentUser,
  LoginHistoryEntry,
  MfaRecoveryCodes,
  MfaSetup,
  UpdateProfileRequest,
  UserSession
} from './auth.models';

@Injectable({ providedIn: 'root' })
export class ProfileApiService {
  private readonly api = inject(ApiClientService);

  getProfile(): Observable<CurrentUser> {
    return this.api.get<CurrentUser>('/profile');
  }

  updateProfile(payload: UpdateProfileRequest): Observable<CurrentUser> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.put<CurrentUser, UpdateProfileRequest>('/profile', payload, { context });
  }

  changePassword(payload: ChangePasswordRequest): Observable<void> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<void, ChangePasswordRequest>('/profile/change-password', payload, { context });
  }

  getMfaSetup(resetKey = false): Observable<MfaSetup> {
    return this.api.get<MfaSetup>('/profile/mfa/setup', { params: { resetKey } });
  }

  enableMfa(verificationCode: string): Observable<MfaRecoveryCodes> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<MfaRecoveryCodes, { verificationCode: string }>(
      '/profile/mfa/enable',
      { verificationCode },
      { context }
    );
  }

  disableMfa(currentPassword: string): Observable<void> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<void, { currentPassword: string }>(
      '/profile/mfa/disable',
      { currentPassword },
      { context }
    );
  }

  regenerateRecoveryCodes(): Observable<MfaRecoveryCodes> {
    return this.api.post<MfaRecoveryCodes, Record<string, never>>('/profile/mfa/recovery-codes', {});
  }

  getSessions(): Observable<UserSession[]> {
    return this.api.get<UserSession[]>('/profile/sessions');
  }

  revokeSession(sessionId: string): Observable<void> {
    return this.api.delete<void>(`/profile/sessions/${sessionId}`);
  }

  revokeOtherSessions(): Observable<void> {
    return this.api.post<void, Record<string, never>>('/profile/sessions/revoke-others', {});
  }

  getMyLoginHistory(request: PagedRequest, suspiciousOnly?: boolean): Observable<PagedResponse<LoginHistoryEntry>> {
    return this.api.getPaged<LoginHistoryEntry>('/profile/login-history', request, {
      params: suspiciousOnly !== undefined ? { suspiciousOnly } : undefined
    });
  }
}
