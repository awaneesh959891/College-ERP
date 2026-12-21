import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthApiService } from './auth-api.service';
import { CurrentUser } from './auth.models';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  const sampleUser: CurrentUser = {
    id: 'u-1',
    tenantId: null,
    email: 'admin@collegeerp.edu',
    firstName: 'Platform',
    lastName: 'Admin',
    displayName: 'Platform Admin',
    timeZone: 'UTC',
    locale: 'en-US',
    emailConfirmed: true,
    mfaEnabled: false,
    roles: ['Platform Super Admin'],
    permissions: ['users.read', 'roles.read']
  };

  it('should initialize CSRF and populate user when /auth/me succeeds', async () => {
    const mockApi = {
      ensureCsrfToken: vi.fn().mockReturnValue(of(undefined)),
      getMe: vi.fn().mockReturnValue(of(sampleUser)),
      logout: vi.fn().mockReturnValue(of(undefined))
    };

    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthApiService, useValue: mockApi }]
    });

    const service = TestBed.inject(AuthService);
    await service.initialize();

    expect(mockApi.ensureCsrfToken).toHaveBeenCalled();
    expect(service.isAuthenticated()).toBe(true);
    expect(service.hasPermission('users.read')).toBe(true);
    expect(service.hasPermission('users.invite')).toBe(false);
    expect(service.hasRole('Platform Super Admin')).toBe(true);
  });

  it('should stay unauthenticated when /auth/me fails with 401', async () => {
    const mockApi = {
      ensureCsrfToken: vi.fn().mockReturnValue(of(undefined)),
      getMe: vi.fn().mockReturnValue(throwError(() => new Error('401'))),
      logout: vi.fn().mockReturnValue(of(undefined))
    };

    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthApiService, useValue: mockApi }]
    });

    const service = TestBed.inject(AuthService);
    await service.initialize();

    expect(service.initialized()).toBe(true);
    expect(service.isAuthenticated()).toBe(false);
    expect(service.user()).toBeNull();
  });
});
