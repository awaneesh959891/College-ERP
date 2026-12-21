import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of } from 'rxjs';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { AuthService } from '@core/auth/auth.service';
import { SaasApiService } from '@core/saas/saas-api.service';
import { SaasPlatformApiService } from '@core/saas-platform/saas-platform-api.service';
import { NotificationService } from '@core/services/notification.service';
import { SaasPlatformOperationsPage } from './saas-platform-operations.page';

describe('SaasPlatformOperationsPage', () => {
  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  it('renders platform audit metrics, maintenance state, feature flags, and support tickets', async () => {
    await TestBed.configureTestingModule({
      imports: [SaasPlatformOperationsPage],
      providers: [
        provideNoopAnimations(),
        { provide: AuthService, useValue: { hasPermission: () => true, user: () => null } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
        { provide: SaasApiService, useValue: { getColleges: () => of({ items: [{ id: 'c1', name: 'Alpha Tech' }] }) } },
        {
          provide: SaasPlatformApiService,
          useValue: {
            getMaintenanceStatus: () => of({ isEnabled: false, title: 'Scheduled Maintenance', message: 'Healthy', allowPlatformAdmins: true, isCurrentlyInMaintenance: false, updatedByEmail: 'admin' }),
            getSupportTickets: () => of([{ id: 't1', collegeId: 'c1', collegeName: 'Alpha Tech', ticketNumber: 'TKT-202612-0001', subject: 'SSO SAML Metadata', category: 'Security', priority: 'High', status: 'Open', createdByEmail: 'it@alpha.edu', slaDueAtUtc: '2026-12-20T00:00:00Z', createdAtUtc: '2026-12-18T00:00:00Z' }]),
            getOffboardingRequests: () => of([]),
            getAuditDashboard: () => of({ totalEventsLast30Days: 142, securityAlertsCount: 2, activeCollegesCount: 6, openSupportTicketsCount: 1, topActions: [{ label: 'saas.subscription.upgrade', count: 5 }], eventsByTenant: [{ label: 'Alpha Tech', count: 14 }], recentEvents: [] }),
            getFeatureFlags: () => of([{ id: 'ff1', key: 'ai_scheduler', name: 'AI Scheduler', description: 'Constraint solver', category: 'Timetable', isEnabledGlobally: true, rolloutPercentage: 50 }]),
            getAllAnnouncements: () => of([])
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(SaasPlatformOperationsPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 0));
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('SaaS Platform Operations & Control Center');
    expect(text).toContain('142');
    expect(text).toContain('ai_scheduler');
    expect(text).toContain('TKT-202612-0001');
  }, 15000);
});
