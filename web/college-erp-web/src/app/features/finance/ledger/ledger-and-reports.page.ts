import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FinanceApiService } from '@core/finance/finance-api.service';
import { LedgerEntryDirection, LedgerJournalEntry, TrialBalance } from '@core/finance/finance.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-ledger-and-reports-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Double-Entry General Ledger & Accounting Exports"
        title="General Ledger & Financial Reports"
        subtitle="Audit balanced trial balance accounts, inspect automated billing/collection/refund journal postings, record manual adjustments, and download accounting exports."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Manual Journal Entry" icon="pi pi-plus" severity="secondary" [outlined]="true" size="small" (onClick)="journalModalOpen = true" />
          <p-button label="Export Excel" icon="pi pi-file-excel" size="small" (onClick)="exportAccounting('xlsx')" />
          <p-button label="Export CSV" icon="pi pi-download" severity="secondary" [outlined]="true" size="small" (onClick)="exportAccounting('csv')" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !trialBalance()) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        <p-tabs [(value)]="activeTab">
          <p-tablist>
            <p-tab value="trial">Trial Balance & Chart of Accounts</p-tab>
            <p-tab value="journals">Journal Entries ({{ entries().length }})</p-tab>
          </p-tablist>

          <p-tabpanels>
            <p-tabpanel value="trial">
              @if (trialBalance(); as tb) {
                <div class="space-y-4 pt-2">
                  <div class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
                    <div>
                      <div class="text-xs uppercase text-[var(--text-muted)]">{{ tb.collegeName }}</div>
                      <div class="text-sm font-semibold">Double-Entry Integrity Check</div>
                    </div>
                    <div class="flex items-center gap-4 font-mono-code text-xs">
                      <span>Total Debit: <strong>{{ tb.totalDebit.toFixed(2) }}</strong></span>
                      <span>Total Credit: <strong>{{ tb.totalCredit.toFixed(2) }}</strong></span>
                      <app-status-badge [label]="tb.isBalanced ? 'Balanced' : 'Unbalanced'" [tone]="tb.isBalanced ? 'success' : 'danger'" />
                    </div>
                  </div>

                  <div class="overflow-x-auto rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)]">
                    <table class="w-full text-sm text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                          <th class="p-3">Code</th>
                          <th class="p-3">Account Name</th>
                          <th class="p-3">Type</th>
                          <th class="p-3 text-right">Debit</th>
                          <th class="p-3 text-right">Credit</th>
                          <th class="p-3 text-right">Net Balance</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-[var(--border-subtle)]">
                        @for (acc of tb.accounts; track acc.id) {
                          <tr class="hover:bg-[var(--surface-hover)]">
                            <td class="p-3 font-mono-code text-xs font-semibold">{{ acc.accountCode }}</td>
                            <td class="p-3 font-medium">{{ acc.accountName }}</td>
                            <td class="p-3 text-xs">{{ acc.accountType }}</td>
                            <td class="p-3 text-right font-mono-code">{{ acc.debitTotal.toFixed(2) }}</td>
                            <td class="p-3 text-right font-mono-code">{{ acc.creditTotal.toFixed(2) }}</td>
                            <td class="p-3 text-right font-mono-code font-semibold">{{ acc.netBalance.toFixed(2) }}</td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              }
            </p-tabpanel>

            <p-tabpanel value="journals">
              <div class="space-y-4 pt-2">
                @if (entries().length === 0) {
                  <app-empty-state title="No journal entries yet" description="Billing, payment verifications, gateway captures, concessions, late fees, and refunds post balanced journal entries automatically." />
                } @else {
                  <div class="space-y-3">
                    @for (je of entries(); track je.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                        <div class="flex flex-wrap items-center justify-between gap-2">
                          <div>
                            <span class="font-mono-code text-xs font-semibold text-[var(--brand-primary)]">{{ je.journalNumber }}</span>
                            <span class="text-xs text-[var(--text-muted)] ml-2">{{ je.entryDate }} · {{ je.referenceType }}</span>
                            <div class="text-sm font-medium">{{ je.description }}</div>
                          </div>
                          <div class="font-mono-code text-xs">DR {{ je.totalDebit.toFixed(2) }} / CR {{ je.totalCredit.toFixed(2) }}</div>
                        </div>
                        <div class="divide-y divide-[var(--border-subtle)] text-xs border-t border-[var(--border-subtle)] pt-2">
                          @for (ln of je.lines; track ln.id) {
                            <div class="flex items-center justify-between py-1">
                              <span><span class="font-mono-code">{{ ln.accountCode }}</span> · {{ ln.accountName }}</span>
                              <span class="font-mono-code font-semibold">{{ ln.direction }} {{ ln.amount.toFixed(2) }}</span>
                            </div>
                          }
                        </div>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="journalModalOpen" header="Post Balanced Manual Journal Entry" [modal]="true" [style]="{ width: '36rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-3 gap-2">
            <div><label for="mj-dt" class="text-xs font-medium">Entry Date</label><input id="mj-dt" type="date" pInputText [(ngModel)]="manualForm.entryDate" class="w-full mt-1" /></div>
            <div class="col-span-2"><label for="mj-desc" class="text-xs font-medium">Description *</label><input id="mj-desc" pInputText [(ngModel)]="manualForm.description" class="w-full mt-1" placeholder="Bank reconciliation adjustment" /></div>
          </div>
          @for (ln of manualForm.lines; track $index) {
            <div class="grid grid-cols-12 gap-2 items-center">
              <p-select [options]="trialBalance()?.accounts ?? []" optionLabel="accountName" optionValue="id" [(ngModel)]="ln.ledgerAccountId" placeholder="Account" styleClass="col-span-5 w-full" />
              <p-select [options]="directions" [(ngModel)]="ln.direction" styleClass="col-span-3 w-full" />
              <input type="number" pInputText [(ngModel)]="ln.amount" placeholder="Amount" class="col-span-4" />
            </div>
          }
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="journalModalOpen = false" />
            <p-button label="Post Entry" icon="pi pi-check" (onClick)="postManualJournal()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class LedgerAndReportsPage implements OnInit {
  private readonly api = inject(FinanceApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notify = inject(NotificationService);

  protected activeTab = 'trial';
  protected readonly trialBalance = signal<TrialBalance | null>(null);
  protected readonly entries = signal<LedgerJournalEntry[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected journalModalOpen = false;
  protected readonly directions: LedgerEntryDirection[] = ['Debit', 'Credit'];
  protected manualForm = {
    entryDate: new Date().toISOString().slice(0, 10),
    description: '',
    lines: [
      { ledgerAccountId: '', direction: 'Debit' as LedgerEntryDirection, amount: 0, narration: '' },
      { ledgerAccountId: '', direction: 'Credit' as LedgerEntryDirection, amount: 0, narration: '' }
    ]
  };

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const [tb, je] = await Promise.all([
        firstValueFrom(this.api.getTrialBalance(collegeId)),
        firstValueFrom(this.api.getJournalEntries(collegeId))
      ]);
      this.trialBalance.set(tb);
      this.entries.set(je);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async postManualJournal(): Promise<void> {
    try {
      await firstValueFrom(this.api.createManualJournalEntry({
        collegeId: this.context.selectedCollegeId(),
        entryDate: this.manualForm.entryDate,
        description: this.manualForm.description,
        lines: this.manualForm.lines.map((l) => ({ ...l, amount: Number(l.amount) }))
      }));
      this.journalModalOpen = false;
      this.notify.success('Balanced journal entry posted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not post journal entry', parseApiError(err).detail);
    }
  }

  async exportAccounting(format: 'xlsx' | 'csv'): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportAccounting(this.context.selectedCollegeId(), format));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = format === 'csv' ? 'finance-accounting-ledger.csv' : 'finance-accounting-ledger.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('Accounting export downloaded');
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }
}
