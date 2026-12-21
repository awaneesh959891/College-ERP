import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AuthService } from '@core/auth/auth.service';
import { SaasApiService } from '@core/saas/saas-api.service';
import { SaasDashboardPageComponent } from './saas-dashboard.page';

describe('SaasDashboardPageComponent', () => {
  let fixture: ComponentFixture<SaasDashboardPageComponent>;

  beforeEach(async () => {
    const mockSaasApi = {
      getDashboard: vi.fn().mockReturnValue(
        of({
          totalColleges: 8,
          activeColleges: 6,
          onboardingColleges: 1,
          pendingApprovals: 1,
          suspendedColleges: 0,
          totalCampuses: 14,
          totalUsersAcrossTenants: 420,
          trialSubscriptions: 2,
          activeSubscriptions: 6,
          estimatedMonthlyRecurringRevenue: 3200,
          statusBreakdown: [{ label: 'Active', count: 6, colorToken: '#16a34a' }],
          planBreakdown: [{ planCode: 'GROWTH', planName: 'Growth', collegeCount: 5, estimatedMonthlyRevenue: 2495 }],
          onboardingTrend: [{ monthLabel: 'Dec 2026', newColleges: 3 }],
          pendingApprovalQueue: [],
          recentActivity: []
        })
      )
    };

    await TestBed.configureTestingModule({
      imports: [SaasDashboardPageComponent],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: SaasApiService, useValue: mockSaasApi },
        { provide: AuthService, useValue: { hasPermission: () => true } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(SaasDashboardPageComponent);
    fixture.detectChanges();
  });

  it('should render SaaS dashboard KPI metrics and charts', () => {
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Multi-College SaaS Dashboard');
    expect(text).toContain('8');
    expect(text).toContain('Pending Approvals');
    expect(text).toContain('Estimated MRR');
  });
});
