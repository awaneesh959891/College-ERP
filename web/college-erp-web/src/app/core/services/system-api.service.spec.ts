import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { SystemApiService } from './system-api.service';

describe('SystemApiService', () => {
  let service: SystemApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(SystemApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should fetch system status from v1 endpoint', () => {
    service.getStatus().subscribe((res) => {
      expect(res.serviceName).toBe('CollegeERP Platform API');
      expect(res.overallStatus).toBe('Healthy');
    });

    const req = httpMock.expectOne('/api/v1/system/status');
    expect(req.request.method).toBe('GET');
    req.flush({
      serviceName: 'CollegeERP Platform API',
      version: '1.0.0',
      apiVersion: 'v1',
      environment: 'Development',
      overallStatus: 'Healthy',
      serverTimeUtc: '2026-12-17T00:00:00Z',
      uptimeSeconds: 12,
      runtimeVersion: '.NET 10.0',
      database: { isConnected: true, provider: 'SqlServer', latencyMs: 4.2, status: 'Connected' },
      modules: []
    });
  });

  it('should post validation probe payload', () => {
    const payload = { correlationTag: 'smoke-01', sampleEmail: 'a@b.edu', priority: 2 };

    service.validateProbe(payload).subscribe((res) => {
      expect(res.validated).toBe(true);
      expect(res.correlationTag).toBe('smoke-01');
    });

    const req = httpMock.expectOne('/api/v1/system/validate-probe');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({
      validated: true,
      ...payload,
      processedAtUtc: '2026-12-17T00:00:00Z',
      apiVersion: 'v1.0'
    });
  });
});
