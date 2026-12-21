import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FinanceApiService } from '@core/finance/finance-api.service';
import { PaymentsAndInvoicesPage } from './payments-and-invoices.page';

describe('PaymentsAndInvoicesPage', () => {
  let fixture: ComponentFixture<PaymentsAndInvoicesPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockApi = {
      getInvoices: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'inv-1',
              invoiceNumber: 'INV-202612-00009',
              studentId: 'stu-1',
              studentIdNumber: 'FIN-101',
              studentName: 'Grace Murray',
              currencyCode: 'USD',
              issueDate: '2026-12-01',
              dueDate: '2026-12-31',
              subTotal: 1000,
              taxTotal: 100,
              discountTotal: 0,
              lateFeeTotal: 0,
              grandTotal: 1100,
              netCollectedAmount: 500,
              balanceAmount: 600,
              status: 'PartiallyPaid'
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 50,
          totalPages: 1
        })
      ),
      getPayments: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50, totalPages: 0 })),
      getOutstandingDues: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50, totalPages: 0 })),
      getRefunds: vi.fn().mockReturnValue(of([])),
      getReminderLogs: vi.fn().mockReturnValue(of([]))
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
      imports: [PaymentsAndInvoicesPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        { provide: FinanceApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(PaymentsAndInvoicesPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders fee invoices and remaining balance collection actions', () => {
    const html = fixture.nativeElement.textContent as string;
    expect(html).toContain('Invoices, Fee Collection & Dues');
    expect(html).toContain('INV-202612-00009');
    expect(html).toContain('Grace Murray');
    expect(html).toContain('600.00');
  });
});
