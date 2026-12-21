import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, firstValueFrom, of } from 'rxjs';
import { AuthApiService } from './auth-api.service';
import { CurrentUser } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly authApi = inject(AuthApiService);
  private readonly router = inject(Router);

  private readonly currentUserSignal = signal<CurrentUser | null>(null);
  private readonly initializedSignal = signal(false);

  readonly user = this.currentUserSignal.asReadonly();
  readonly initialized = this.initializedSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.currentUserSignal() !== null);
  readonly isPlatformAdmin = computed(() => {
    const user = this.currentUserSignal();
    return (
      !!user &&
      !user.tenantId &&
      (user.roles.includes('Platform Super Admin') || user.roles.includes('Platform Support Admin'))
    );
  });

  async initialize(): Promise<void> {
    try {
      await firstValueFrom(this.authApi.ensureCsrfToken().pipe(catchError(() => of(undefined))));
      const me = await firstValueFrom(this.authApi.getMe().pipe(catchError(() => of(null))));
      this.currentUserSignal.set(me);
    } finally {
      this.initializedSignal.set(true);
    }
  }

  setAuthenticatedUser(user: CurrentUser | null): void {
    const wasAuthenticated = this.currentUserSignal() !== null;
    this.currentUserSignal.set(user);
    if (!wasAuthenticated && user !== null) {
      void firstValueFrom(this.authApi.ensureCsrfToken().pipe(catchError(() => of(undefined))));
    }
  }

  async refreshCurrentUser(): Promise<CurrentUser | null> {
    const me = await firstValueFrom(this.authApi.getMe().pipe(catchError(() => of(null))));
    this.currentUserSignal.set(me);
    return me;
  }

  async logout(redirectToLogin = true): Promise<void> {
    try {
      await firstValueFrom(this.authApi.logout().pipe(catchError(() => of(undefined))));
    } finally {
      this.currentUserSignal.set(null);
      await firstValueFrom(this.authApi.ensureCsrfToken().pipe(catchError(() => of(undefined))));
      if (redirectToLogin) {
        await this.router.navigateByUrl('/auth/login');
      }
    }
  }

  clearSessionState(): void {
    this.currentUserSignal.set(null);
  }

  hasPermission(permission: string): boolean {
    const user = this.currentUserSignal();
    return user?.permissions.includes(permission) ?? false;
  }

  hasAnyPermission(permissions: readonly string[]): boolean {
    if (permissions.length === 0) return true;
    const user = this.currentUserSignal();
    if (!user) return false;
    return permissions.some((p) => user.permissions.includes(p));
  }

  hasRole(role: string): boolean {
    const user = this.currentUserSignal();
    return user?.roles.includes(role) ?? false;
  }
}
