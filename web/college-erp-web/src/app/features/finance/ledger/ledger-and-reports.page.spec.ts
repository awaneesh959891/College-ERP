import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FinanceApiService } from '@core/finance/finance-api.service';
import { LedgerAndReportsPage } from './ledger-and-reports.page';

describe('LedgerAndReportsPage', () => {
  let fixture: ComponentFixture<LedgerAndReportsPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockApi = {
      getTrialBalance: vi.fn().mockReturnValue(
        of({
          collegeName: 'Alpha University',
          generatedAtUtc: '2026-12-17T10:00:00Z',
          totalDebit: 2400,
          totalCredit: 2400,
          isBalanced: true,
          accounts: [
            {
              id: 'acc-1',
              accountCode: '1100',
              accountName: 'Student Tuition & Fee Receivables',
              accountType: 'Asset',
              isSystemAccount: true,
              isActive: true,
              debitTotal: 1200,
              creditTotal: 600,
              netBalance: 600
            }
          ]
        })
      ),
      getJournalEntries: vi.fn().mockReturnValue(of([]))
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
      imports: [LedgerAndReportsPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        { provide: FinanceApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(LedgerAndReportsPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders trial balance integrity badge and chart of accounts', () => {
    const html = fixture.nativeElement.textContent as string;
    expect(html).toContain('General Ledger & Financial Reports');
    expect(html).toContain('Balanced');
    expect(html).toContain('Student Tuition & Fee Receivables');
    expect(html).toContain('2400.00');
  });
});
