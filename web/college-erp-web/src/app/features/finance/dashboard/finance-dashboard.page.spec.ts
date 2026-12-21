import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FinanceApiService } from '@core/finance/finance-api.service';
import { FinanceDashboardPage } from './finance-dashboard.page';

describe('FinanceDashboardPage', () => {
  let fixture: ComponentFixture<FinanceDashboardPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockApi = {
      getDashboard: vi.fn().mockReturnValue(
        of({
          collegeId: 'col-1',
          collegeName: 'Alpha University',
          currencyCode: 'USD',
          totalBilledAmount: 120000,
          totalCollectedNet: 96000,
          totalOutstandingAmount: 24000,
          totalOverdueAmount: 4500,
          totalConcessionsAwarded: 8000,
          totalRefundedAmount: 1200,
          collectionRatePercent: 80,
          totalInvoicesCount: 48,
          overdueInvoicesCount: 4,
          pendingVerificationsCount: 2,
          pendingRefundsCount: 1,
          revenueTrend: [{ periodLabel: 'Dec 2026', billedAmount: 40000, collectedAmount: 36000, refundedAmount: 0 }],
          channelBreakdown: [{ channelName: 'OnlineGateway', transactionCount: 25, totalAmount: 65000 }],
          recentPayments: [
            {
              id: 'pay-1',
              paymentNumber: 'PAY-202612-00001',
              idempotencyKey: 'idem-1',
              studentId: 'stu-1',
              studentIdNumber: 'CS-101',
              studentName: 'Ada Lovelace',
              feeInvoiceId: 'inv-1',
              invoiceNumber: 'INV-202612-00001',
              channel: 'OnlineGateway',
              providerName: 'HostedCheckout',
              amount: 1250,
              refundedAmount: 0,
              refundableAmount: 1250,
              currencyCode: 'USD',
              status: 'Captured',
              receiptNumber: 'RCT-202612-00001',
              reconciliationStatus: 'Matched'
            }
          ]
        })
      )
    };

    const mockContext = {
      ensureInitialized: vi.fn().mockResolvedValue(undefined),
      selectedCollegeId: vi.fn().mockReturnValue('col-1'),
      selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
      colleges: vi.fn().mockReturnValue([{ id: 'col-1', name: 'Alpha University', code: 'ALP' }]),
      isPlatformScope: vi.fn().mockReturnValue(false),
      selectCollege: vi.fn(),
      loading: vi.fn().mockReturnValue(false)
    };

    await TestBed.configureTestingModule({
      imports: [FinanceDashboardPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        { provide: FinanceApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(FinanceDashboardPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders finance KPIs, revenue charts, and recent transaction table', () => {
    const html = fixture.nativeElement.textContent as string;
    expect(html).toContain('Finance Control Center');
    expect(html).toContain('80% collection rate');
    expect(html).toContain('PAY-202612-00001');
    expect(html).toContain('Ada Lovelace');
  });
});
