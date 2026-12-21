import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FinanceApiService } from '@core/finance/finance-api.service';
import { SAAS_FEATURES, SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import {
  FeeInvoiceDetail,
  FeeInvoiceListItem,
  FeeReminderLog,
  FinancePayment,
  InvoiceStatus,
  OnlineCheckoutSession,
  OutstandingDueRow,
  PaymentChannel,
  PaymentReceipt,
  PaymentReconciliationSummary,
  PaymentRefund,
  PaymentStatus,
  ReminderChannel
} from '@core/finance/finance.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-payments-and-invoices-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    TextareaModule,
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
        eyebrow="Billing, Gateways, Receipts, Refunds & Reconciliation"
        title="Invoices, Fee Collection & Dues"
        subtitle="Preview student fee invoices, initiate hosted online payments with idempotency keys, record & verify offline payments, approve refunds, dispatch reminders, and reconcile gateway settlements."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (entitlements.hasFeature(features.FEE_ONLINE_PAYMENTS)) {
            <p-button label="Run Gateway Reconciliation" icon="pi pi-sync" severity="secondary" [outlined]="true" size="small" (onClick)="runReconciliation()" />
          }
          <p-button label="Send Due Reminders" icon="pi pi-bell" size="small" (onClick)="sendOverdueReminders()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && invoices().length === 0 && payments().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        <p-tabs [(value)]="activeTab">
          <p-tablist>
            <p-tab value="invoices">Invoices ({{ invoices().length }})</p-tab>
            <p-tab value="payments">Payments & Receipts ({{ payments().length }})</p-tab>
            <p-tab value="dues">Outstanding Dues ({{ dues().length }})</p-tab>
            <p-tab value="refunds">Refunds ({{ refunds().length }})</p-tab>
            <p-tab value="reconcile">Reconciliation & Reminders</p-tab>
          </p-tablist>

          <p-tabpanels>
            <p-tabpanel value="invoices">
              <div class="space-y-4 pt-2">
                @if (invoices().length === 0) {
                  <app-empty-state title="No fee invoices found" description="Assign fee structures in Fee Configuration to generate itemized student invoices." />
                } @else {
                  <div class="overflow-x-auto rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)]">
                    <table class="w-full text-sm text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                          <th class="p-3">Invoice #</th>
                          <th class="p-3">Student</th>
                          <th class="p-3">Due Date</th>
                          <th class="p-3 text-right">Total</th>
                          <th class="p-3 text-right">Collected</th>
                          <th class="p-3 text-right">Balance</th>
                          <th class="p-3">Status</th>
                          <th class="p-3">Actions</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-[var(--border-subtle)]">
                        @for (inv of invoices(); track inv.id) {
                          <tr class="hover:bg-[var(--surface-hover)]">
                            <td class="p-3 font-mono-code text-xs font-semibold">{{ inv.invoiceNumber }}</td>
                            <td class="p-3">
                              <div class="font-medium">{{ inv.studentName }}</div>
                              <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ inv.studentIdNumber }}</div>
                            </td>
                            <td class="p-3 font-mono-code text-xs">{{ inv.dueDate }}</td>
                            <td class="p-3 text-right font-mono-code">{{ inv.currencyCode }} {{ inv.grandTotal.toFixed(2) }}</td>
                            <td class="p-3 text-right font-mono-code text-emerald-600">{{ inv.netCollectedAmount.toFixed(2) }}</td>
                            <td class="p-3 text-right font-mono-code font-semibold">{{ inv.balanceAmount.toFixed(2) }}</td>
                            <td class="p-3"><app-status-badge [label]="inv.status" [tone]="invoiceTone(inv.status)" /></td>
                            <td class="p-3 flex flex-wrap gap-1.5">
                              <p-button label="Preview" icon="pi pi-eye" severity="secondary" [outlined]="true" size="small" (onClick)="openInvoicePreview(inv.id)" />
                              <p-button label="Print / PDF" icon="pi pi-file-pdf" severity="secondary" [outlined]="true" size="small" (onClick)="printInvoiceDirect(inv.id)" />
                              @if (inv.balanceAmount > 0) {
                                @if (entitlements.hasFeature(features.FEE_ONLINE_PAYMENTS)) {
                                  <p-button label="Pay Online" icon="pi pi-globe" size="small" (onClick)="openOnlinePayModal(inv)" />
                                }
                                <p-button label="Offline Desk" icon="pi pi-money-bill" severity="secondary" [outlined]="true" size="small" (onClick)="openOfflinePayModal(inv)" />
                              }
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="payments">
              <div class="space-y-4 pt-2">
                @if (payments().length === 0) {
                  <app-empty-state title="No payment transactions yet" description="Collect online or offline payments against issued invoices to issue tamper-evident receipts." />
                } @else {
                  <div class="overflow-x-auto rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)]">
                    <table class="w-full text-sm text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                          <th class="p-3">Payment #</th>
                          <th class="p-3">Student & Invoice</th>
                          <th class="p-3">Channel / Method</th>
                          <th class="p-3 text-right">Amount</th>
                          <th class="p-3">Status</th>
                          <th class="p-3">Reconciliation</th>
                          <th class="p-3">Actions</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-[var(--border-subtle)]">
                        @for (pay of payments(); track pay.id) {
                          <tr class="hover:bg-[var(--surface-hover)]">
                            <td class="p-3 font-mono-code text-xs">
                              <div class="font-semibold">{{ pay.paymentNumber }}</div>
                              <div class="text-[var(--text-muted)]">{{ pay.receiptNumber || 'Unverified' }}</div>
                            </td>
                            <td class="p-3">
                              <div class="font-medium">{{ pay.studentName }}</div>
                              <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ pay.invoiceNumber }}</div>
                            </td>
                            <td class="p-3 text-xs">{{ pay.channel }}<div class="text-[var(--text-muted)]">{{ pay.paymentMethodSummary }}</div></td>
                            <td class="p-3 text-right font-mono-code font-semibold">{{ pay.currencyCode }} {{ pay.amount.toFixed(2) }}</td>
                            <td class="p-3"><app-status-badge [label]="pay.status" [tone]="paymentTone(pay.status)" /></td>
                            <td class="p-3"><app-status-badge [label]="pay.reconciliationStatus" [tone]="pay.reconciliationStatus === 'Matched' ? 'success' : pay.reconciliationStatus === 'Discrepancy' ? 'danger' : 'neutral'" /></td>
                            <td class="p-3 flex flex-wrap gap-1.5">
                              @if (pay.status === 'PendingVerification') {
                                <p-button label="Verify" icon="pi pi-check" severity="success" size="small" (onClick)="verifyPayment(pay.id)" />
                              }
                              @if (pay.receiptNumber) {
                                <p-button label="Receipt" icon="pi pi-eye" severity="secondary" [outlined]="true" size="small" (onClick)="openReceiptModal(pay.id)" />
                                <p-button label="Print / PDF" icon="pi pi-print" severity="secondary" [outlined]="true" size="small" (onClick)="printReceiptDirect(pay.id)" />
                              }
                              @if (pay.refundableAmount > 0 && (pay.status === 'Captured' || pay.status === 'Verified' || pay.status === 'PartiallyRefunded')) {
                                <p-button label="Refund" icon="pi pi-replay" severity="warn" [outlined]="true" size="small" (onClick)="openRefundModal(pay)" />
                              }
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="dues">
              <div class="space-y-4 pt-2">
                @if (dues().length === 0) {
                  <app-empty-state title="No outstanding student dues" description="All active invoices are fully settled." />
                } @else {
                  <div class="overflow-x-auto rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)]">
                    <table class="w-full text-sm text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                          <th class="p-3">Student</th>
                          <th class="p-3">Invoice #</th>
                          <th class="p-3">Due Date</th>
                          <th class="p-3">Overdue</th>
                          <th class="p-3 text-right">Balance Due</th>
                          <th class="p-3">Action</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-[var(--border-subtle)]">
                        @for (d of dues(); track d.invoiceId) {
                          <tr class="hover:bg-[var(--surface-hover)]">
                            <td class="p-3">
                              <div class="font-medium">{{ d.studentName }}</div>
                              <div class="text-xs text-[var(--text-muted)]">{{ d.studentIdNumber }} · {{ d.email }}</div>
                            </td>
                            <td class="p-3 font-mono-code text-xs">{{ d.invoiceNumber }}</td>
                            <td class="p-3 font-mono-code text-xs">{{ d.dueDate }}</td>
                            <td class="p-3">
                              <app-status-badge [label]="d.daysOverdue > 0 ? d.daysOverdue + ' days' : 'Upcoming'" [tone]="d.daysOverdue > 0 ? 'danger' : 'warning'" />
                            </td>
                            <td class="p-3 text-right font-mono-code font-semibold">{{ d.currencyCode }} {{ d.balanceAmount.toFixed(2) }}</td>
                            <td class="p-3">
                              <p-button label="Remind" icon="pi pi-envelope" severity="secondary" [outlined]="true" size="small" (onClick)="sendSingleReminder(d.invoiceId)" />
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="refunds">
              <div class="space-y-4 pt-2">
                @if (refunds().length === 0) {
                  <app-empty-state title="No refund requests" description="Refund requests initiated against verified or captured payments appear here for finance approval." />
                } @else {
                  <div class="overflow-x-auto rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)]">
                    <table class="w-full text-sm text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                          <th class="p-3">Refund #</th>
                          <th class="p-3">Student & Payment</th>
                          <th class="p-3">Reason</th>
                          <th class="p-3 text-right">Amount</th>
                          <th class="p-3">Status</th>
                          <th class="p-3">Approval</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-[var(--border-subtle)]">
                        @for (r of refunds(); track r.id) {
                          <tr class="hover:bg-[var(--surface-hover)]">
                            <td class="p-3 font-mono-code text-xs font-semibold">{{ r.refundNumber }}</td>
                            <td class="p-3">
                              <div class="font-medium">{{ r.studentName }}</div>
                              <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ r.paymentNumber }} · {{ r.invoiceNumber }}</div>
                            </td>
                            <td class="p-3 text-xs">{{ r.reason }}</td>
                            <td class="p-3 text-right font-mono-code font-semibold">{{ r.currencyCode }} {{ r.amount.toFixed(2) }}</td>
                            <td class="p-3"><app-status-badge [label]="r.status" [tone]="r.status === 'Processed' ? 'success' : r.status === 'Rejected' ? 'danger' : 'warning'" /></td>
                            <td class="p-3 flex gap-1.5">
                              @if (r.status === 'PendingApproval') {
                                <p-button label="Approve" icon="pi pi-check" severity="success" size="small" (onClick)="reviewRefund(r.id, true)" />
                                <p-button label="Reject" icon="pi pi-times" severity="danger" [outlined]="true" size="small" (onClick)="reviewRefund(r.id, false)" />
                              }
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="reconcile">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-2">
                <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold m-0">Gateway Settlement Reconciliation</h3>
                    @if (entitlements.hasFeature(features.FEE_ONLINE_PAYMENTS)) {
                      <p-button label="Run Check" icon="pi pi-sync" size="small" (onClick)="runReconciliation()" />
                    }
                  </div>
                  @if (reconSummary(); as rc) {
                    <div class="grid grid-cols-3 gap-2 text-xs bg-[var(--surface-muted)] rounded-xl p-3">
                      <div>Checked: <strong class="font-mono-code">{{ rc.totalChecked }}</strong></div>
                      <div>Matched: <strong class="font-mono-code text-emerald-600">{{ rc.matchedCount }}</strong></div>
                      <div>Pending/Diff: <strong class="font-mono-code text-amber-600">{{ rc.pendingCount + rc.discrepancyCount }}</strong></div>
                    </div>
                  } @else {
                    <p class="text-xs text-[var(--text-muted)] m-0">Click "Run Check" to compare local payment records against the hosted payment provider settlements.</p>
                  }
                </section>

                <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                  <h3 class="text-sm font-semibold m-0">Dispatched Fee Reminders ({{ reminderLogs().length }})</h3>
                  <div class="space-y-2 max-h-72 overflow-y-auto text-xs">
                    @for (log of reminderLogs(); track log.id) {
                      <div class="flex items-center justify-between rounded-xl border border-[var(--border-subtle)] p-2.5">
                        <div>
                          <div class="font-medium">{{ log.studentName }} ({{ log.invoiceNumber }})</div>
                          <div class="text-[var(--text-muted)]">{{ log.subject }}</div>
                        </div>
                        <span class="font-mono-code font-semibold">{{ log.dueAmount.toFixed(2) }}</span>
                      </div>
                    }
                  </div>
                </section>
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="invoiceModalOpen" header="Fee Invoice Preview" [modal]="true" [style]="{ width: '44rem', maxWidth: '96vw' }">
        @if (selectedInvoiceDetail(); as det) {
          <div class="space-y-4">
            <div class="flex items-start justify-between border-b border-[var(--border-subtle)] pb-3">
              <div>
                <div class="text-xs uppercase text-[var(--text-muted)]">{{ det.collegeName }}</div>
                <h3 class="text-lg font-semibold font-mono-code m-0">{{ det.invoice.invoiceNumber }}</h3>
                <div class="text-xs text-[var(--text-muted)]">{{ det.invoice.studentName }} ({{ det.invoice.studentIdNumber }})</div>
              </div>
              <div class="text-right text-xs font-mono-code">
                <div>Issued: {{ det.invoice.issueDate }}</div>
                <div>Due: {{ det.invoice.dueDate }}</div>
                <app-status-badge [label]="det.invoice.status" [tone]="invoiceTone(det.invoice.status)" />
              </div>
            </div>

            <table class="w-full text-xs text-left border-collapse">
              <thead>
                <tr class="border-b border-[var(--border-subtle)] text-[var(--text-muted)]">
                  <th class="py-1.5">Component</th>
                  <th class="py-1.5 text-right">Base</th>
                  <th class="py-1.5 text-right">Tax</th>
                  <th class="py-1.5 text-right">Total</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-[var(--border-subtle)]">
                @for (ln of det.lines; track ln.id) {
                  <tr>
                    <td class="py-1.5">{{ ln.componentCode }} · {{ ln.description }}</td>
                    <td class="py-1.5 text-right font-mono-code">{{ ln.baseAmount.toFixed(2) }}</td>
                    <td class="py-1.5 text-right font-mono-code">{{ ln.taxAmount.toFixed(2) }} ({{ ln.taxRatePercent }}%)</td>
                    <td class="py-1.5 text-right font-mono-code font-semibold">{{ ln.lineTotal.toFixed(2) }}</td>
                  </tr>
                }
              </tbody>
            </table>

            <div class="rounded-xl bg-[var(--surface-muted)] p-3 text-xs space-y-1">
              <div class="flex justify-between"><span>Concessions / Scholarships</span><span class="font-mono-code">-{{ det.invoice.discountTotal.toFixed(2) }}</span></div>
              <div class="flex justify-between"><span>Late Fees</span><span class="font-mono-code">{{ det.invoice.lateFeeTotal.toFixed(2) }}</span></div>
              <div class="flex justify-between font-semibold text-sm border-t border-[var(--border-subtle)] pt-1"><span>Grand Total</span><span class="font-mono-code">{{ det.invoice.currencyCode }} {{ det.invoice.grandTotal.toFixed(2) }}</span></div>
              <div class="flex justify-between font-semibold"><span>Remaining Balance</span><span class="font-mono-code text-[var(--brand-primary)]">{{ det.invoice.currencyCode }} {{ det.invoice.balanceAmount.toFixed(2) }}</span></div>
            </div>

            <div class="flex justify-end gap-2">
              <p-button label="Official Print / Save PDF" icon="pi pi-print" severity="secondary" [outlined]="true" (onClick)="openOfficialInvoice(det)" />
              <p-button label="Close" (onClick)="invoiceModalOpen = false" />
            </div>
          </div>
        }
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="onlineModalOpen" header="Hosted Online Checkout (Zero Card Storage)" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p class="text-xs text-[var(--text-muted)] m-0">No card numbers or CVVs are handled by ERP servers. Payment is finalized only upon verified HMAC webhook confirmation.</p>
          <div><label for="on-amt" class="text-xs font-medium">Amount *</label><input id="on-amt" type="number" pInputText [(ngModel)]="onlineForm.amount" class="w-full mt-1" /></div>
          <div><label for="on-idem" class="text-xs font-medium">Idempotency Key *</label><input id="on-idem" pInputText [(ngModel)]="onlineForm.idempotencyKey" class="w-full mt-1 font-mono-code text-xs" /></div>
          @if (lastCheckoutSession(); as ses) {
            <div class="rounded-xl border border-emerald-300 bg-emerald-50/50 p-3 text-xs space-y-1">
              <div class="font-semibold">Checkout Session Created ({{ ses.providerOrderId }})</div>
              <div class="font-mono-code break-all">{{ ses.checkoutUrl }}</div>
            </div>
          }
          <div class="flex justify-end gap-2">
            <p-button label="Close" severity="secondary" [text]="true" (onClick)="onlineModalOpen = false" />
            <p-button label="Create Checkout Session" icon="pi pi-lock" (onClick)="submitOnlinePayment()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="offlineModalOpen" header="Record Offline Desk Payment" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-2 gap-2">
            <div><label for="off-ch" class="text-xs font-medium">Channel</label><p-select inputId="off-ch" [options]="offlineChannels" [(ngModel)]="offlineForm.channel" styleClass="w-full mt-1" /></div>
            <div><label for="off-amt" class="text-xs font-medium">Amount *</label><input id="off-amt" type="number" pInputText [(ngModel)]="offlineForm.amount" class="w-full mt-1" /></div>
          </div>
          <div><label for="off-ref" class="text-xs font-medium">Bank / Cheque / UPI Ref</label><input id="off-ref" pInputText [(ngModel)]="offlineForm.externalReference" class="w-full mt-1" /></div>
          <div><label for="off-idem" class="text-xs font-medium">Idempotency Key *</label><input id="off-idem" pInputText [(ngModel)]="offlineForm.idempotencyKey" class="w-full mt-1 font-mono-code text-xs" /></div>
          <div class="flex items-center gap-2">
            <p-checkbox [(ngModel)]="offlineForm.verifyImmediately" [binary]="true" inputId="off-ver" />
            <label for="off-ver" class="text-xs">Verify immediately & issue official receipt</label>
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="offlineModalOpen = false" />
            <p-button label="Record Payment" icon="pi pi-check" (onClick)="submitOfflinePayment()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="receiptModalOpen" header="Official Payment Receipt" [modal]="true" [style]="{ width: '34rem', maxWidth: '95vw' }">
        @if (selectedReceipt(); as rct) {
          <div class="space-y-3 text-xs">
            <div class="flex justify-between border-b border-[var(--border-subtle)] pb-2">
              <div>
                <div class="font-semibold text-sm">{{ rct.collegeName }}</div>
                <div class="font-mono-code text-[var(--brand-primary)] font-semibold">{{ rct.receiptNumber }}</div>
              </div>
              <div class="text-right font-mono-code">
                <div>Payment: {{ rct.paymentNumber }}</div>
                <div>Invoice: {{ rct.invoiceNumber }}</div>
              </div>
            </div>
            <div><strong>Student:</strong> {{ rct.studentName }} ({{ rct.studentIdNumber }})</div>
            <div class="rounded-xl bg-[var(--surface-muted)] p-3 flex justify-between items-center">
              <span>Amount Received ({{ rct.channel }})</span>
              <strong class="text-base font-mono-code">{{ rct.currencyCode }} {{ rct.amount.toFixed(2) }}</strong>
            </div>
            <div class="font-mono-code text-[11px] text-[var(--text-muted)] break-all">Verification SHA-256: {{ rct.verificationHash }}</div>
            <div class="flex justify-end gap-2">
              <p-button label="Official Print / Save PDF" icon="pi pi-print" severity="secondary" [outlined]="true" (onClick)="openOfficialReceipt(rct)" />
              <p-button label="Close" (onClick)="receiptModalOpen = false" />
            </div>
          </div>
        }
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="refundModalOpen" header="Request Fee Refund" [modal]="true" [style]="{ width: '26rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <div><label for="rf-amt" class="text-xs font-medium">Refund Amount *</label><input id="rf-amt" type="number" pInputText [(ngModel)]="refundForm.amount" class="w-full mt-1" /></div>
          <div><label for="rf-rsn" class="text-xs font-medium">Reason *</label><textarea id="rf-rsn" pTextarea rows="3" [(ngModel)]="refundForm.reason" class="w-full mt-1"></textarea></div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="refundModalOpen = false" />
            <p-button label="Submit Refund Request" icon="pi pi-check" (onClick)="submitRefund()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class PaymentsAndInvoicesPage implements OnInit {
  private readonly api = inject(FinanceApiService);
  private readonly context = inject(AdminCollegeContextService);
  protected readonly entitlements = inject(SubscriptionEntitlementService);
  protected readonly features = SAAS_FEATURES;
  private readonly notify = inject(NotificationService);
  private readonly officialDocs = inject(OfficialDocumentService);

  protected activeTab = 'invoices';
  protected readonly invoices = signal<FeeInvoiceListItem[]>([]);
  protected readonly payments = signal<FinancePayment[]>([]);
  protected readonly dues = signal<OutstandingDueRow[]>([]);
  protected readonly refunds = signal<PaymentRefund[]>([]);
  protected readonly reminderLogs = signal<FeeReminderLog[]>([]);
  protected readonly reconSummary = signal<PaymentReconciliationSummary | null>(null);
  protected readonly selectedInvoiceDetail = signal<FeeInvoiceDetail | null>(null);
  protected readonly selectedReceipt = signal<PaymentReceipt | null>(null);
  protected readonly lastCheckoutSession = signal<OnlineCheckoutSession | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected invoiceModalOpen = false;
  protected onlineModalOpen = false;
  protected offlineModalOpen = false;
  protected receiptModalOpen = false;
  protected refundModalOpen = false;

  protected readonly offlineChannels: PaymentChannel[] = ['Cash', 'BankTransfer', 'Cheque', 'Upi', 'DemandDraft'];
  protected onlineForm = { feeInvoiceId: '', amount: 0, idempotencyKey: '' };
  protected offlineForm = {
    feeInvoiceId: '',
    channel: 'BankTransfer' as PaymentChannel,
    amount: 0,
    externalReference: '',
    idempotencyKey: '',
    verifyImmediately: true
  };
  protected refundForm = { financePaymentId: '', amount: 0, reason: '' };

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const [inv, pay, due, rfd, rem] = await Promise.all([
        firstValueFrom(this.api.getInvoices({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.api.getPayments({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.api.getOutstandingDues({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.api.getRefunds(collegeId)),
        firstValueFrom(this.api.getReminderLogs(collegeId))
      ]);
      this.invoices.set(inv.items);
      this.payments.set(pay.items);
      this.dues.set(due.items);
      this.refunds.set(rfd);
      this.reminderLogs.set(rem);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async openInvoicePreview(invoiceId: string): Promise<void> {
    try {
      const detail = await firstValueFrom(this.api.getInvoiceDetail(invoiceId, this.context.selectedCollegeId()));
      this.selectedInvoiceDetail.set(detail);
      this.invoiceModalOpen = true;
    } catch (err) {
      this.notify.error('Could not load invoice', parseApiError(err).detail);
    }
  }

  protected openOnlinePayModal(inv: FeeInvoiceListItem): void {
    this.lastCheckoutSession.set(null);
    this.onlineForm = {
      feeInvoiceId: inv.id,
      amount: inv.balanceAmount,
      idempotencyKey: `ONL-${inv.invoiceNumber}-${Date.now()}`
    };
    this.onlineModalOpen = true;
  }

  async submitOnlinePayment(): Promise<void> {
    try {
      const session = await firstValueFrom(this.api.initiateOnlinePayment({
        collegeId: this.context.selectedCollegeId(),
        feeInvoiceId: this.onlineForm.feeInvoiceId,
        amount: Number(this.onlineForm.amount),
        idempotencyKey: this.onlineForm.idempotencyKey
      }));
      this.lastCheckoutSession.set(session);
      this.notify.success('Checkout session created', `Order ${session.providerOrderId} awaiting gateway webhook confirmation.`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Checkout initiation failed', parseApiError(err).detail);
    }
  }

  protected openOfflinePayModal(inv: FeeInvoiceListItem): void {
    this.offlineForm = {
      feeInvoiceId: inv.id,
      channel: 'BankTransfer',
      amount: inv.balanceAmount,
      externalReference: '',
      idempotencyKey: `OFF-${inv.invoiceNumber}-${Date.now()}`,
      verifyImmediately: true
    };
    this.offlineModalOpen = true;
  }

  async submitOfflinePayment(): Promise<void> {
    try {
      await firstValueFrom(this.api.recordOfflinePayment({
        collegeId: this.context.selectedCollegeId(),
        feeInvoiceId: this.offlineForm.feeInvoiceId,
        channel: this.offlineForm.channel,
        amount: Number(this.offlineForm.amount),
        idempotencyKey: this.offlineForm.idempotencyKey,
        externalReference: this.offlineForm.externalReference || null,
        verifyImmediately: this.offlineForm.verifyImmediately
      }));
      this.offlineModalOpen = false;
      this.notify.success('Offline payment recorded');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not record payment', parseApiError(err).detail);
    }
  }

  async verifyPayment(paymentId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.verifyOfflinePayment(paymentId, {
        collegeId: this.context.selectedCollegeId(),
        remarks: 'Verified via Finance Operations Console'
      }));
      this.notify.success('Payment verified & receipt generated');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Verification failed', parseApiError(err).detail);
    }
  }

  async openReceiptModal(paymentId: string): Promise<void> {
    try {
      const receipt = await firstValueFrom(this.api.getReceipt(paymentId, this.context.selectedCollegeId()));
      this.selectedReceipt.set(receipt);
      this.receiptModalOpen = true;
    } catch (err) {
      this.notify.error('Could not load receipt', parseApiError(err).detail);
    }
  }

  protected openRefundModal(pay: FinancePayment): void {
    this.refundForm = { financePaymentId: pay.id, amount: pay.refundableAmount, reason: '' };
    this.refundModalOpen = true;
  }

  async submitRefund(): Promise<void> {
    try {
      await firstValueFrom(this.api.submitRefund({
        collegeId: this.context.selectedCollegeId(),
        financePaymentId: this.refundForm.financePaymentId,
        amount: Number(this.refundForm.amount),
        reason: this.refundForm.reason
      }));
      this.refundModalOpen = false;
      this.notify.success('Refund request submitted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Refund request failed', parseApiError(err).detail);
    }
  }

  async reviewRefund(refundId: string, approve: boolean): Promise<void> {
    try {
      await firstValueFrom(this.api.reviewRefund(refundId, {
        collegeId: this.context.selectedCollegeId(),
        approve,
        reviewerNotes: approve ? 'Approved by Finance' : 'Declined by Finance'
      }));
      this.notify.success(approve ? 'Refund approved & processed' : 'Refund rejected');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Refund review failed', parseApiError(err).detail);
    }
  }

  async sendSingleReminder(invoiceId: string): Promise<void> {
    await this.dispatchReminders([invoiceId]);
  }

  async sendOverdueReminders(): Promise<void> {
    await this.dispatchReminders(this.dues().map((d) => d.invoiceId));
  }

  private async dispatchReminders(invoiceIds: string[]): Promise<void> {
    try {
      const logs = await firstValueFrom(this.api.sendReminders({
        collegeId: this.context.selectedCollegeId(),
        invoiceIds,
        channel: 'Both' as ReminderChannel
      }));
      this.notify.success('Fee reminders sent', `Dispatched ${logs.length} reminder notifications.`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Reminder dispatch failed', parseApiError(err).detail);
    }
  }

  async runReconciliation(): Promise<void> {
    try {
      const summary = await firstValueFrom(this.api.runReconciliation({ collegeId: this.context.selectedCollegeId() }));
      this.reconSummary.set(summary);
      this.activeTab = 'reconcile';
      this.notify.success('Reconciliation finished', `${summary.matchedCount}/${summary.totalChecked} gateway payments matched.`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Reconciliation failed', parseApiError(err).detail);
    }
  }

  async printInvoiceDirect(invoiceId: string): Promise<void> {
    try {
      const detail = await firstValueFrom(this.api.getInvoiceDetail(invoiceId, this.context.selectedCollegeId()));
      this.officialDocs.openFeeInvoice(detail);
    } catch (err) {
      this.notify.error('Could not generate invoice', parseApiError(err).detail);
    }
  }

  protected openOfficialInvoice(detail: FeeInvoiceDetail): void {
    this.officialDocs.openFeeInvoice(detail);
  }

  async printReceiptDirect(paymentId: string): Promise<void> {
    try {
      const receipt = await firstValueFrom(this.api.getReceipt(paymentId, this.context.selectedCollegeId()));
      this.officialDocs.openFeeReceipt(receipt);
    } catch (err) {
      this.notify.error('Could not generate receipt', parseApiError(err).detail);
    }
  }

  protected openOfficialReceipt(receipt: PaymentReceipt): void {
    this.officialDocs.openFeeReceipt(receipt);
  }

  protected printWindow(): void {
    const det = this.selectedInvoiceDetail();
    if (det && this.invoiceModalOpen) {
      this.officialDocs.openFeeInvoice(det);
      return;
    }
    const rct = this.selectedReceipt();
    if (rct && this.receiptModalOpen) {
      this.officialDocs.openFeeReceipt(rct);
      return;
    }
    window.print();
  }

  protected invoiceTone(status: InvoiceStatus): BadgeTone {
    switch (status) {
      case 'Paid': return 'success';
      case 'PartiallyPaid':
      case 'Issued': return 'warning';
      case 'Overdue':
      case 'Voided': return 'danger';
    }
  }

  protected paymentTone(status: PaymentStatus): BadgeTone {
    switch (status) {
      case 'Captured':
      case 'Verified': return 'success';
      case 'Initiated':
      case 'PendingVerification':
      case 'PartiallyRefunded': return 'warning';
      case 'Failed':
      case 'Refunded': return 'danger';
    }
  }
}
