import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { SaasApiService } from './saas-api.service';

describe('SaasApiService', () => {
  let service: SaasApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(SaasApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should call GET /api/v1/saas/dashboard', () => {
    service.getDashboard().subscribe((res) => {
      expect(res.totalColleges).toBe(4);
      expect(res.activeColleges).toBe(3);
    });

    const req = httpMock.expectOne('/api/v1/saas/dashboard');
    expect(req.request.method).toBe('GET');
    req.flush({
      totalColleges: 4,
      activeColleges: 3,
      onboardingColleges: 0,
      pendingApprovals: 1,
      suspendedColleges: 0,
      totalCampuses: 6,
      totalUsersAcrossTenants: 120,
      trialSubscriptions: 1,
      activeSubscriptions: 3,
      estimatedMonthlyRecurringRevenue: 1497,
      statusBreakdown: [],
      planBreakdown: [],
      onboardingTrend: [],
      pendingApprovalQueue: [],
      recentActivity: []
    });
  });

  it('should send FormData when uploading college logo', () => {
    const file = new File(['svg'], 'logo.svg', { type: 'image/svg+xml' });
    service.uploadLogo('col-1', file).subscribe();

    const req = httpMock.expectOne('/api/v1/colleges/col-1/logo');
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    req.flush({});
  });
});
