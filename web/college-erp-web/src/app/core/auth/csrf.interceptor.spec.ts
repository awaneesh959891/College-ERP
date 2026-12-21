import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthApiService } from './auth-api.service';
import { csrfAndCredentialsInterceptor } from './csrf.interceptor';

describe('csrfAndCredentialsInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    document.cookie = 'XSRF-TOKEN=test-csrf-token-value; path=/';

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthApiService, useValue: {} },
        provideHttpClient(withInterceptors([csrfAndCredentialsInterceptor])),
        provideHttpClientTesting()
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should attach withCredentials and X-CSRF-TOKEN on mutating API calls', () => {
    http.post('/api/v1/roles', { name: 'Tester' }).subscribe();

    const req = httpMock.expectOne('/api/v1/roles');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.headers.get('X-CSRF-TOKEN')).toBe('test-csrf-token-value');
    req.flush({});
  });

  it('should attach withCredentials without X-CSRF-TOKEN on GET calls', () => {
    http.get('/api/v1/auth/me').subscribe();

    const req = httpMock.expectOne('/api/v1/auth/me');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.headers.has('X-CSRF-TOKEN')).toBe(false);
    req.flush({});
  });
});
