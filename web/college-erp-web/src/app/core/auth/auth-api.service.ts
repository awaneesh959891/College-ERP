import { HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { SKIP_ERROR_TOAST, SKIP_LOADING } from '@core/http/http-context.tokens';
import { ApiClientService } from '@core/services/api-client.service';
import {
  AcceptInvitationRequest,
  BootstrapAdminRequest,
  BootstrapStatus,
  CurrentUser,
  ExternalProvider,
  LoginRequest,
  LoginResult,
  MfaVerifyRequest,
  ResetPasswordRequest,
  VerifyEmailRequest
} from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly api = inject(ApiClientService);

  ensureCsrfToken(): Observable<void> {
    const context = new HttpContext().set(SKIP_LOADING, true).set(SKIP_ERROR_TOAST, true);
    return this.api.get<void>('/auth/csrf-token', { context });
  }

  getBootstrapStatus(): Observable<BootstrapStatus> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.get<BootstrapStatus>('/auth/bootstrap-status', { context });
  }

  bootstrapSuperAdmin(payload: BootstrapAdminRequest): Observable<CurrentUser> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<CurrentUser, BootstrapAdminRequest>('/auth/bootstrap-admin', payload, { context });
  }

  login(payload: LoginRequest): Observable<LoginResult> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<LoginResult, LoginRequest>('/auth/login', payload, { context });
  }

  verifyMfa(payload: MfaVerifyRequest): Observable<LoginResult> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<LoginResult, MfaVerifyRequest>('/auth/mfa/verify', payload, { context });
  }

  logout(): Observable<void> {
    return this.api.post<void, Record<string, never>>('/auth/logout', {});
  }

  getMe(): Observable<CurrentUser> {
    const context = new HttpContext().set(SKIP_LOADING, true).set(SKIP_ERROR_TOAST, true);
    return this.api.get<CurrentUser>('/auth/me', { context });
  }

  acceptInvitation(payload: AcceptInvitationRequest): Observable<void> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<void, AcceptInvitationRequest>('/auth/accept-invitation', payload, { context });
  }

  verifyEmail(payload: VerifyEmailRequest): Observable<void> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<void, VerifyEmailRequest>('/auth/verify-email', payload, { context });
  }

  resendVerification(email: string): Observable<void> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<void, { email: string }>('/auth/resend-verification', { email }, { context });
  }

  forgotPassword(email: string): Observable<void> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<void, { email: string }>('/auth/forgot-password', { email }, { context });
  }

  resetPassword(payload: ResetPasswordRequest): Observable<void> {
    const context = new HttpContext().set(SKIP_ERROR_TOAST, true);
    return this.api.post<void, ResetPasswordRequest>('/auth/reset-password', payload, { context });
  }

  getExternalProviders(): Observable<ExternalProvider[]> {
    const context = new HttpContext().set(SKIP_LOADING, true).set(SKIP_ERROR_TOAST, true);
    return this.api.get<ExternalProvider[]>('/auth/external-providers', { context });
  }
}
