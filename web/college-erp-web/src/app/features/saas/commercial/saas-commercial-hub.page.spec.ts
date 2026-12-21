import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of } from 'rxjs';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { SaasApiService } from '@core/saas/saas-api.service';
import { SaasPlatformApiService } from '@core/saas-platform/saas-platform-api.service';
import { NotificationService } from '@core/services/notification.service';
import { SaasCommercialHubPage } from './saas-commercial-hub.page';

describe('SaasCommercialHubPage', () => {
  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  it('renders plan change cards, subscription invoices, custom domains, and API keys', async () => {
    await TestBed.configureTestingModule({
      imports: [SaasCommercialHubPage],
      providers: [
        provideNoopAnimations(),
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: AdminCollegeContextService,
          useValue: {
            ensureInitialized: vi.fn().mockResolvedValue(undefined),
            selectedCollegeId: vi.fn().mockReturnValue('col-1'),
            selectedCollegeName: vi.fn().mockReturnValue('Alpha Tech'),
            isPlatformScope: vi.fn().mockReturnValue(false),
            colleges: vi.fn().mockReturnValue([]),
            selectCollege: vi.fn()
          }
        },
        {
          provide: SaasApiService,
          useValue: {
            getPublicPlans: () => of([{ id: 'p1', code: 'GROWTH', name: 'Growth', description: 'Growth tier', monthlyPrice: 299, annualPrice: 2990, currencyCode: 'USD', trialDays: 14, isPublic: true, isActive: true, sortOrder: 2, maxCampuses: 3, maxUsers: 200, maxStudents: 5000, maxFaculty: 400, maxStorageMb: 10240, features: [], activeTenantCount: 1 }])
          }
        },
        {
          provide: SaasPlatformApiService,
          useValue: {
            getInvoices: () => of([{ id: 'inv-1', invoiceNumber: 'INV-202612-0001', collegeId: 'col-1', collegeSubscriptionId: 'sub-1', subscriptionPlanId: 'p1', planNameSnapshot: 'Growth', billingCycle: 'Monthly', invoiceType: 'UpgradeProration', status: 'Issued', subtotalAmount: 299, prorationCreditAmount: 50, taxAmount: 0, totalAmount: 249, currencyCode: 'USD', periodStartUtc: '2026-12-01', periodEndUtc: '2027-01-01', issuedAtUtc: '2026-12-18', dueAtUtc: '2027-01-01', lineItemsJson: '[]' }]),
            getMetering: () => of({ collegeId: 'col-1', currentPeriodKey: '2026-12', currentPeriodMetrics: [{ metricType: 'ApiCalls', periodKey: '2026-12', totalQuantity: 1250, unit: 'calls' }], recentRecords: [] }),
            getOnboardingTasks: () => of([]),
            getDomains: () => of([{ id: 'd1', domainName: 'portal.alphatech.edu', verificationMethod: 'DNS_TXT', verificationToken: 'tok-123', status: 'SslActive', isPrimary: true }]),
            getWhiteLabel: () => of({ id: 'wl-1', collegeId: 'col-1', brandDisplayName: 'Alpha Tech', customPortalTitle: 'Alpha Portal', hidePoweredByBadge: true, customEmailFromName: 'Alpha Support', customCssVariablesJson: '{}' }),
            getIntegrations: () => of([]),
            getWebhooks: () => of([]),
            getApiKeys: () => of([{ id: 'ak-1', name: 'SIS Sync', keyPrefix: 'cerp_live_123', scopesCsv: 'students.read', rateLimitPerMinute: 120, isRevoked: false }]),
            getSupportTickets: () => of([]),
            getActiveAnnouncements: () => of([])
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(SaasCommercialHubPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 0));
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Subscription, Billing, Custom Domains & API Access');
    expect(text).toContain('INV-202612-0001');
    expect(text).toContain('portal.alphatech.edu');
    expect(text).toContain('SIS Sync');
  }, 15000);
});
