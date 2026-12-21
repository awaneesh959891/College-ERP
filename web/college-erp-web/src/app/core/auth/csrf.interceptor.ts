import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '@env/environment';
import { AuthService } from './auth.service';

const MUTATING_METHODS = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);

function readCookie(name: string): string | null {
  if (typeof document === 'undefined' || !document.cookie) {
    return null;
  }

  const encodedName = `${encodeURIComponent(name)}=`;
  const parts = document.cookie.split(';');
  for (const part of parts) {
    const trimmed = part.trim();
    if (trimmed.startsWith(encodedName)) {
      return decodeURIComponent(trimmed.slice(encodedName.length));
    }
  }

  return null;
}

export const csrfAndCredentialsInterceptor: HttpInterceptorFn = (req, next) => {
  const isApiCall = req.url.startsWith('/api') || req.url.startsWith(environment.apiBaseUrl);
  if (!isApiCall) {
    return next(req);
  }

  const authService = inject(AuthService);
  const router = inject(Router);

  let headers = req.headers;
  if (MUTATING_METHODS.has(req.method.toUpperCase()) && !headers.has('X-CSRF-TOKEN')) {
    const csrfToken = readCookie('XSRF-TOKEN');
    if (csrfToken) {
      headers = headers.set('X-CSRF-TOKEN', csrfToken);
    }
  }

  const cloned = req.clone({
    withCredentials: true,
    headers
  });

  return next(cloned).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        !req.url.includes('/auth/me') &&
        !req.url.includes('/auth/login') &&
        !req.url.includes('/auth/mfa/verify') &&
        authService.isAuthenticated()
      ) {
        authService.clearSessionState();
        void router.navigate(['/auth/login'], { queryParams: { reason: 'session_expired' } });
      }

      return throwError(() => error);
    })
  );
};
