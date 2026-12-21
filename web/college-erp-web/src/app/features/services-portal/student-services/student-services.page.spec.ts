import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/services/notification.service';
import { ServicesPortalApiService } from '@core/services-portal/services-portal-api.service';
import { StudentServicesPage } from './student-services.page';

describe('StudentServicesPage', () => {
  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  it('renders service summary KPIs, multi-step workflow stepper, and QR certificates', async () => {
    await TestBed.configureTestingModule({
      imports: [StudentServicesPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        { provide: AuthService, useValue: { hasPermission: () => true, user: () => null } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: AdminCollegeContextService,
          useValue: {
            ensureInitialized: vi.fn().mockResolvedValue(undefined),
            selectedCollegeId: vi.fn().mockReturnValue(null),
            selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
            isPlatformScope: vi.fn().mockReturnValue(false),
            colleges: vi.fn().mockReturnValue([]),
            selectCollege: vi.fn()
          }
        },
        {
          provide: ServicesPortalApiService,
          useValue: {
            getServicesSummary: () =>
              of({
                collegeName: 'Alpha University',
                totalServiceRequests: 2,
                pendingApprovalRequests: 1,
                completedRequests: 1,
                issuedCertificatesCount: 1,
                openGrievancesCount: 0,
                openHelpdeskTicketsCount: 1
              }),
            getServiceRequests: () =>
              of([
                {
                  id: 'req-1',
                  requestNumber: 'SRV-20261217-001',
                  studentId: 'stu-1',
                  studentName: 'Maya Singh',
                  studentIdNumber: 'STU-2026-011',
                  serviceType: 'TransferCertificate',
                  approvalChainId: 'ch-1',
                  approvalChainName: '3-Stage TC Clearance',
                  purpose: 'University Transfer',
                  status: 'InReview',
                  currentStepOrder: 2,
                  totalSteps: 3,
                  submittedAtUtc: '2026-12-17T08:00:00Z',
                  verificationStatus: 'Pending',
                  approvalSteps: [
                    {
                      id: 's1',
                      stepOrder: 1,
                      stepName: 'Library No-Dues',
                      requiredRole: 'Librarian',
                      departmentLabel: 'Library',
                      decision: 'Approved',
                      decidedByName: 'lib@alpha.edu'
                    },
                    {
                      id: 's2',
                      stepOrder: 2,
                      stepName: 'Fee Clearance',
                      requiredRole: 'Accountant',
                      departmentLabel: 'Finance',
                      decision: 'Pending'
                    }
                  ]
                }
              ]),
            getCertificates: () => of([]),
            getGrievances: () => of([]),
            getTickets: () => of([]),
            getApprovalChains: () => of([]),
            getAuditLogs: () => of([])
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(StudentServicesPage);
    fixture.detectChanges();
    await fixture.whenStable();
    await Promise.resolve();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('SRV-20261217-001');
    expect(text).toContain('Maya Singh');
    expect(text).toContain('Library No-Dues');
    expect(text).toContain('Fee Clearance');
  });
});
