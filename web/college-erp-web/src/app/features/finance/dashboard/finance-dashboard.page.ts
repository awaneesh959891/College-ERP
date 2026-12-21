import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FinanceApiService } from '@core/finance/finance-api.service';
import { FinanceDashboard, PaymentStatus } from '@core/finance/finance.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { formatInr } from '@shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-finance-dashboard-page',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    ButtonModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    DonutChartComponent,
    BarChartComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Finance & Fee Analytics"
        title="Finance Control Center"
        subtitle="Track fee collections, outstanding receivables, overdue balances, scholarships, refunds, and accounting ledger exports."
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/finance/configuration" class="no-underline">
            <p-button label="Fee Setup & Taxes" icon="pi pi-sliders-h" severity="secondary" [outlined]="true" size="small" />
          </a>
          <a routerLink="/finance/operations" class="no-underline">
            <p-button label="Invoices & Collection" icon="pi pi-credit-card" severity="secondary" [outlined]="true" size="small" />
          </a>
          <p-button label="Export Excel" icon="pi pi-file-excel" size="small" (onClick)="exportReport('xlsx')" />
          <p-button label="Export CSV" icon="pi pi-download" severity="secondary" [outlined]="true" size="small" (onClick)="exportReport('csv')" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state
          [title]="error()!.title"
          [detail]="error()!.detail"
          [correlationId]="error()!.correlationId"
          (retry)="loadAll()"
        />
      } @else if (loading() && !dashboard()) {
        <app-skeleton-loader [rows]="5" />
      } @else if (dashboard(); as db) {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Total Billed"
            [value]="formatAmount(db.totalBilledAmount, db.currencyCode)"
            [hint]="db.totalInvoicesCount + ' active invoices issued'"
            icon="pi pi-file-invoice"
          />
          <app-metric-card
            label="Net Collected"
            [value]="formatAmount(db.totalCollectedNet, db.currencyCode)"
            [hint]="db.collectionRatePercent + '% collection rate'"
            icon="pi pi-wallet"
          />
          <app-metric-card
            label="Outstanding Dues"
            [value]="formatAmount(db.totalOutstandingAmount, db.currencyCode)"
            [hint]="db.overdueInvoicesCount + ' overdue · ' + formatAmount(db.totalOverdueAmount, db.currencyCode)"
            icon="pi pi-clock"
          />
          <app-metric-card
            label="Scholarships & Refunds"
            [value]="formatAmount(db.totalConcessionsAwarded, db.currencyCode)"
            [hint]="formatAmount(db.totalRefundedAmount, db.currencyCode) + ' refunded · ' + db.pendingRefundsCount + ' pending'"
            icon="pi pi-percentage"
          />
        </div>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
            <div class="flex items-center justify-between">
              <div>
                <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Monthly Collection Trend</h2>
                <p class="text-xs text-[var(--text-muted)] m-0">Collected vs. billed fee volume across the last 6 months</p>
              </div>
              <span class="text-xs font-mono-code text-[var(--text-muted)]">{{ db.pendingVerificationsCount }} pending desk approvals</span>
            </div>
            <app-bar-chart [data]="trendBars()" ariaLabel="Monthly collection trend" />
          </section>

          <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
            <div>
              <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Payment Channel Mix</h2>
              <p class="text-xs text-[var(--text-muted)] m-0">Net settled amount by collection channel</p>
            </div>
            <app-donut-chart [slices]="channelSlices()" ariaLabel="Payment channel mix" />
          </section>
        </div>

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
          <div class="flex items-center justify-between">
            <div>
              <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Recent Fee Transactions</h2>
              <p class="text-xs text-[var(--text-muted)] m-0">Latest gateway captures, offline desk entries, and verified receipts</p>
            </div>
            <a routerLink="/finance/ledger" class="text-xs font-medium text-[var(--brand-primary)] no-underline hover:underline">
              Open General Ledger & Trial Balance →
            </a>
          </div>

          @if (db.recentPayments.length === 0) {
            <app-empty-state
              title="No payments recorded yet"
              description="Assign fee structures to students and collect online or offline payments to populate recent transactions."
            />
          } @else {
            <div class="overflow-x-auto">
              <table class="w-full text-sm text-left border-collapse">
                <thead>
                  <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                    <th class="py-2 pr-4">Payment #</th>
                    <th class="py-2 pr-4">Student</th>
                    <th class="py-2 pr-4">Invoice</th>
                    <th class="py-2 pr-4">Channel</th>
                    <th class="py-2 pr-4 text-right">Amount</th>
                    <th class="py-2 pr-4">Receipt</th>
                    <th class="py-2">Status</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-[var(--border-subtle)]">
                  @for (pay of db.recentPayments; track pay.id) {
                    <tr class="hover:bg-[var(--surface-hover)] transition-colors">
                      <td class="py-2.5 pr-4 font-mono-code text-xs font-semibold">{{ pay.paymentNumber }}</td>
                      <td class="py-2.5 pr-4">
                        <div class="font-medium text-[var(--text-primary)]">{{ pay.studentName }}</div>
                        <div class="text-xs text-[var(--text-muted)] font-mono-code">{{ pay.studentIdNumber }}</div>
                      </td>
                      <td class="py-2.5 pr-4 font-mono-code text-xs">{{ pay.invoiceNumber }}</td>
                      <td class="py-2.5 pr-4 text-xs">{{ pay.channel }}</td>
                      <td class="py-2.5 pr-4 text-right font-mono-code font-medium">{{ formatAmount(pay.amount, pay.currencyCode) }}</td>
                      <td class="py-2.5 pr-4 font-mono-code text-xs text-[var(--text-muted)]">{{ pay.receiptNumber || 'Pending' }}</td>
                      <td class="py-2.5">
                        <app-status-badge [label]="pay.status" [tone]="statusTone(pay.status)" />
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
      }
    </div>
  `
})
export class FinanceDashboardPage implements OnInit {
  private readonly api = inject(FinanceApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notify = inject(NotificationService);

  protected readonly dashboard = signal<FinanceDashboard | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly trendBars = computed<BarDatum[]>(() => {
    const db = this.dashboard();
    if (!db) return [];
    return db.revenueTrend.map((p) => ({
      label: p.periodLabel,
      value: Math.round(p.collectedAmount),
      subLabel: `Billed ${db.currencyCode} ${Math.round(p.billedAmount)}`
    }));
  });

  protected readonly channelSlices = computed<ChartSlice[]>(() => {
    const db = this.dashboard();
    if (!db) return [];
    const palette = ['#10b981', '#3b82f6', '#6366f1', '#f59e0b', '#8b5cf6', '#64748b'];
    return db.channelBreakdown.map((c, idx) => ({
      label: c.channelName,
      count: Math.max(1, Math.round(c.totalAmount)),
      colorToken: palette[idx % palette.length]
    }));
  });

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const data = await firstValueFrom(this.api.getDashboard(this.context.selectedCollegeId()));
      this.dashboard.set(data);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async exportReport(format: 'xlsx' | 'csv'): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportAccounting(this.context.selectedCollegeId(), format));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = format === 'csv' ? 'finance-accounting-ledger.csv' : 'finance-accounting-ledger.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('Accounting export downloaded', `Generated ${format.toUpperCase()} ledger export.`);
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }

  protected formatMoney(val: number): string {
    return val.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  protected formatAmount(val: number, currencyCode?: string | null): string {
    return formatInr(val, currencyCode || 'INR');
  }

  protected statusTone(status: PaymentStatus): BadgeTone {
    switch (status) {
      case 'Captured':
      case 'Verified':
        return 'success';
      case 'PendingVerification':
      case 'Initiated':
      case 'PartiallyRefunded':
        return 'warning';
      case 'Failed':
      case 'Refunded':
        return 'danger';
    }
  }
}
