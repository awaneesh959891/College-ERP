import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, firstValueFrom, of } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { AdmissionsApiService } from '@core/admissions/admissions-api.service';
import { AdmissionApplicationDetail, AdmissionDocument } from '@core/admissions/admissions.models';
import { AuthApiService } from '@core/auth/auth-api.service';
import { ThemeService } from '@core/services/theme.service';
import { parseApiError } from '@core/http/problem-details.util';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { AutoFocusDirective } from '@shared/directives/auto-focus.directive';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';

@Component({
  selector: 'app-application-tracker-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    ToastModule,
    AutoFocusDirective,
    StatusBadgeComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-toast position="top-right" />
    <div class="min-h-screen bg-[var(--surface-canvas)] text-[var(--text-primary)]">
      <header class="sticky top-0 z-30 border-b border-[var(--border-subtle)] bg-[var(--surface-card)]/90 backdrop-blur-md">
        <div class="max-w-6xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between gap-4">
          <a routerLink="/admissions/portal" class="flex items-center gap-2.5 no-underline text-[var(--text-primary)]">
            <span class="w-9 h-9 rounded-xl flex items-center justify-center text-white font-bold text-sm" style="background: var(--gradient-brand);">
              CE
            </span>
            <div>
              <div class="text-sm font-semibold">Application Tracker</div>
              <div class="text-[11px] text-[var(--text-muted)]">Live Status, Offers & Enrollment</div>
            </div>
          </a>

          <div class="flex items-center gap-2">
            <a routerLink="/admissions/portal" class="no-underline">
              <p-button label="Admission Portal" icon="pi pi-home" severity="secondary" [outlined]="true" size="small" />
            </a>
            <p-button
              [icon]="theme.isDark() ? 'pi pi-sun' : 'pi pi-moon'"
              severity="secondary"
              [text]="true"
              size="small"
              ariaLabel="Toggle theme"
              (onClick)="theme.toggleDarkMode()"
            />
          </div>
        </div>
      </header>

      <main class="max-w-6xl mx-auto px-4 sm:px-6 py-8 space-y-6 animate-page-enter">
        <!-- Lookup Card -->
        <section class="surface-card p-6 space-y-4">
          <div>
            <h1 class="text-xl font-semibold m-0">Track Your Admission Application</h1>
            <p class="text-xs text-[var(--text-secondary)] mt-1 mb-0">
              Enter the Application Number and 8-character Tracking Access Code issued upon submission.
            </p>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-3 items-end">
            <div class="space-y-1.5">
              <label for="trk-num" class="block text-xs font-medium">Application Number</label>
              <input id="trk-num" type="text" pInputText appAutoFocus [(ngModel)]="applicationNumber" placeholder="APP-COL-2026-0001-XYZ" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="trk-code" class="block text-xs font-medium">Tracking Access Code</label>
              <input id="trk-code" type="text" pInputText [(ngModel)]="trackingCode" placeholder="8-char code" class="w-full" />
            </div>
            <div>
              <p-button
                label="Track Status"
                icon="pi pi-search"
                [loading]="loading()"
                styleClass="w-full"
                (onClick)="lookup()"
              />
            </div>
          </div>

          @if (errorMessage()) {
            <app-error-state title="Unable to retrieve application" [detail]="errorMessage()!" [retryable]="false" />
          }
        </section>

        @if (detail(); as app) {
          <!-- Overview Banner + Student ID -->
          <section class="surface-card p-6 space-y-4 animate-card-enter">
            <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
              <div>
                <div class="flex items-center gap-2 flex-wrap">
                  <span class="font-mono-code text-xs font-semibold text-[var(--text-muted)]">{{ app.applicationNumber }}</span>
                  <app-status-badge [label]="app.currentStage" [tone]="stageTone(app.currentStage)" />
                  @if (app.meritRank) {
                    <app-status-badge [label]="'Merit Rank #' + app.meritRank" tone="info" />
                  }
                </div>
                <h2 class="text-xl font-semibold mt-1 mb-0">{{ app.firstName }} {{ app.lastName }}</h2>
                <p class="text-xs text-[var(--text-secondary)] m-0">
                  {{ app.collegeName }} · {{ app.admissionCycleTitle }} · {{ app.preferredCourseName }}
                </p>
              </div>

              @if (app.generatedStudentId) {
                <div class="rounded-xl bg-emerald-500/15 border border-emerald-500/30 px-4 py-3 text-right">
                  <div class="text-[11px] uppercase font-semibold text-emerald-700 dark:text-emerald-300">Official Student ID</div>
                  <div class="text-lg font-mono-code font-bold text-emerald-700 dark:text-emerald-300">{{ app.generatedStudentId }}</div>
                </div>
              }
            </div>

            <!-- Configured Workflow Stages -->
            <div class="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-5 gap-2 pt-2">
              @for (wf of app.workflowStages; track wf.stage) {
                <div
                  class="rounded-lg px-3 py-2 border text-xs"
                  [class.border-indigo-500]="app.currentStage === wf.stage"
                  [class.bg-indigo-500/10]="app.currentStage === wf.stage"
                  [class.border-[var(--border-subtle)]]="app.currentStage !== wf.stage"
                >
                  <div class="font-semibold truncate">{{ wf.order }}. {{ wf.label }}</div>
                </div>
              }
            </div>
          </section>

          <!-- Offer Letter & Fee Payment -->
          @if (app.offerLetter; as offer) {
            <section class="surface-card p-6 space-y-4">
              <div class="flex items-center justify-between flex-wrap gap-2">
                <div>
                  <h3 class="text-base font-semibold m-0">{{ offer.subjectLine }}</h3>
                  <p class="text-xs text-[var(--text-muted)] m-0">
                    Offer {{ offer.offerNumber }} · Valid until {{ offer.validUntilUtc | date: 'mediumDate' }}
                  </p>
                </div>
                <app-status-badge
                  [label]="offer.status"
                  [tone]="offer.status === 'Accepted' ? 'success' : offer.status === 'Declined' ? 'danger' : 'info'"
                />
              </div>
              <pre class="whitespace-pre-wrap font-sans text-sm bg-[var(--surface-muted)] rounded-xl p-4 m-0">{{ offer.renderedBody }}</pre>
              <div class="text-xs text-[var(--text-secondary)]">{{ offer.tuitionFeeSummary }}</div>

              @if (offer.status === 'Issued') {
                <div class="flex flex-wrap justify-end gap-2">
                  <p-button label="Print / Save Offer Letter" icon="pi pi-file-pdf" severity="secondary" [outlined]="true" (onClick)="officialDocs.openAdmissionOfferLetter(app, offer)" />
                  <p-button label="Decline Offer" severity="danger" [outlined]="true" [loading]="acting()" (onClick)="respondOffer(false)" />
                  <p-button label="Accept Provisional Offer" icon="pi pi-check" [loading]="acting()" (onClick)="respondOffer(true)" />
                </div>
              } @else {
                <div class="flex justify-end">
                  <p-button label="Print / Save Offer Letter" icon="pi pi-file-pdf" severity="secondary" [outlined]="true" (onClick)="officialDocs.openAdmissionOfferLetter(app, offer)" />
                </div>
              }
            </section>
          }

          @if (app.payments.length > 0) {
            <section class="surface-card p-5 space-y-3">
              <h3 class="text-base font-semibold m-0">Payment Receipts</h3>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                @for (pay of app.payments; track pay.id) {
                  <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-3 text-xs">
                    <div>
                      <div class="font-mono-code font-semibold">{{ pay.receiptNumber }}</div>
                      <div class="text-[var(--text-secondary)]">{{ pay.purpose }} · ₹{{ pay.amount | number: '1.0-2' }} ({{ pay.status }})</div>
                    </div>
                    <p-button label="Print Receipt" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openAdmissionPaymentReceipt(app, pay)" />
                  </div>
                }
              </div>
            </section>
          }

          @if (app.requiredAdmissionFee > 0 && !app.admissionFeePaid && app.offerLetter?.status === 'Accepted') {
            <section class="surface-card p-6 space-y-4 border-l-4 border-l-indigo-500">
              <h3 class="text-base font-semibold m-0">Pay Admission Enrollment Fee</h3>
              <p class="text-xs text-[var(--text-secondary)] m-0">
                Complete {{ app.currencyCode }} {{ app.requiredAdmissionFee | number: '1.2-2' }} admission fee to finalize enrollment and generate your Student ID.
              </p>
              <div class="grid grid-cols-1 sm:grid-cols-3 gap-3 items-end">
                <div class="space-y-1.5">
                  <label for="trk-pay-method" class="block text-xs font-medium">Method</label>
                  <p-select inputId="trk-pay-method" [options]="paymentMethods" [(ngModel)]="paymentForm.method" styleClass="w-full" />
                </div>
                <div class="space-y-1.5">
                  <label for="trk-pay-ref" class="block text-xs font-medium">Transaction Ref</label>
                  <input id="trk-pay-ref" type="text" pInputText [(ngModel)]="paymentForm.reference" class="w-full" />
                </div>
                <p-button label="Pay Admission Fee" icon="pi pi-credit-card" [loading]="acting()" (onClick)="payAdmissionFee()" />
              </div>
            </section>
          }

          <!-- Documents & Vertical Timeline -->
          <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <section class="surface-card p-5 space-y-4">
              <div class="flex items-center justify-between gap-2">
                <h3 class="text-base font-semibold m-0">Submitted Documents</h3>
                <div class="flex items-center gap-2">
                  <label for="trk-doc-upload" class="sr-only">Upload additional document</label>
                  <input
                    id="trk-doc-upload"
                    type="file"
                    accept=".pdf,.png,.jpg,.jpeg,.webp"
                    [disabled]="acting()"
                    (change)="uploadAdditionalDoc($event)"
                    class="text-xs max-w-52 cursor-pointer"
                  />
                </div>
              </div>
              <div class="space-y-2.5">
                @for (doc of app.documents; track doc.id) {
                  <div class="rounded-lg border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-3">
                    <div class="min-w-0">
                      <div class="text-sm font-medium truncate">{{ doc.documentName }}</div>
                      <div class="text-xs text-[var(--text-muted)] truncate">{{ doc.fileName }}</div>
                    </div>
                    <div class="flex items-center gap-2 shrink-0">
                      <app-status-badge
                        [label]="doc.status"
                        [tone]="doc.status === 'Verified' ? 'success' : doc.status === 'Rejected' ? 'danger' : 'warning'"
                      />
                      <p-button icon="pi pi-eye" severity="secondary" [text]="true" size="small" ariaLabel="Preview document" (onClick)="previewDocument(doc)" />
                    </div>
                  </div>
                }
              </div>
            </section>

            <section class="surface-card p-5 space-y-4">
              <h3 class="text-base font-semibold m-0">Status Timeline</h3>
              <ol class="space-y-3 list-none p-0 m-0">
                @for (item of app.timeline; track item.id) {
                  <li class="flex gap-3 text-xs border-l-2 border-indigo-500/40 pl-3 py-0.5">
                    <div class="space-y-0.5">
                      <div class="font-semibold text-sm text-[var(--text-primary)]">{{ item.action }}</div>
                      @if (item.remarks) {
                        <div class="text-[var(--text-secondary)]">{{ item.remarks }}</div>
                      }
                      <div class="text-[var(--text-muted)]">{{ item.occurredAtUtc | date: 'medium' }} · {{ item.actorName }}</div>
                    </div>
                  </li>
                }
              </ol>
            </section>
          </div>
        }
      </main>

      <!-- Document Preview Dialog -->
      <p-dialog [maximizable]="true" [dismissableMask]="true"
        appendTo="body"
        [visible]="previewOpen()"
        (visibleChange)="closePreview($event)"
        [header]="previewTitle()"
        [modal]="true"
        [style]="{ width: '56rem', maxWidth: '94vw' }"
      >
        @if (previewSafeUrl()) {
          @if (previewIsImage()) {
            <img [src]="previewSafeUrl()!" [alt]="previewTitle()" class="max-h-[70vh] mx-auto rounded-lg" />
          } @else {
            <iframe [src]="previewSafeUrl()!" title="Document Preview" class="w-full h-[70vh] rounded-lg border border-[var(--border-subtle)]"></iframe>
          }
        }
      </p-dialog>
    </div>
  `
})
export class ApplicationTrackerPage implements OnInit {
  private readonly admissionsApi = inject(AdmissionsApiService);
  private readonly authApi = inject(AuthApiService, { optional: true });
  private readonly route = inject(ActivatedRoute);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly notifications = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);
  protected readonly theme = inject(ThemeService);

  protected applicationNumber = '';
  protected trackingCode = '';
  protected readonly loading = signal(false);
  protected readonly acting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly detail = signal<AdmissionApplicationDetail | null>(null);

  protected readonly previewOpen = signal(false);
  protected readonly previewTitle = signal('Document Preview');
  protected readonly previewSafeUrl = signal<SafeResourceUrl | null>(null);
  protected readonly previewIsImage = signal(false);
  private rawObjectUrl: string | null = null;

  protected readonly paymentMethods = ['Card', 'BankTransfer', 'UPI', 'OnlinePortal'];
  protected paymentForm = {
    method: 'Card',
    reference: `ADM-${Date.now().toString().slice(-8)}`
  };

  ngOnInit(): void {
    this.authApi?.ensureCsrfToken().pipe(catchError(() => of(undefined))).subscribe();
    const qp = this.route.snapshot.queryParamMap;
    this.applicationNumber = qp.get('app') ?? '';
    this.trackingCode = qp.get('code') ?? '';
    if (this.applicationNumber && this.trackingCode) {
      void this.lookup();
    }
  }

  protected stageTone(stage: string): 'success' | 'warning' | 'danger' | 'info' | 'neutral' {
    if (stage === 'Enrolled' || stage === 'Approved' || stage === 'FeePaid') return 'success';
    if (stage === 'Rejected' || stage === 'Withdrawn') return 'danger';
    if (stage === 'Waitlisted') return 'warning';
    return 'info';
  }

  async lookup(): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set(null);
    try {
      this.detail.set(
        await firstValueFrom(this.admissionsApi.trackApplication(this.applicationNumber, this.trackingCode))
      );
    } catch (err) {
      this.errorMessage.set(parseApiError(err).detail);
    } finally {
      this.loading.set(false);
    }
  }

  async respondOffer(accept: boolean): Promise<void> {
    this.acting.set(true);
    try {
      await firstValueFrom(this.admissionsApi.respondToOffer(this.applicationNumber, this.trackingCode, accept));
      this.notifications.success(accept ? 'Offer accepted!' : 'Offer declined');
      await this.lookup();
    } catch (err) {
      this.notifications.error('Action failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async payAdmissionFee(): Promise<void> {
    this.acting.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.recordPublicPayment({
          applicationNumber: this.applicationNumber,
          trackingAccessCode: this.trackingCode,
          purpose: 'AdmissionFee',
          paymentMethod: this.paymentForm.method,
          transactionReference: this.paymentForm.reference
        })
      );
      this.notifications.success('Admission fee recorded');
      await this.lookup();
    } catch (err) {
      this.notifications.error('Payment failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async uploadAdditionalDoc(event: Event): Promise<void> {
    const app = this.detail();
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!app || !file) return;
    if (!/\.(pdf|png|jpe?g|webp)$/i.test(file.name)) {
      this.notifications.warn('Unsupported File', 'Only PDF, PNG, JPG, JPEG, and WEBP files are permitted.');
      input.value = '';
      return;
    }
    if (file.size <= 0 || file.size > 5 * 1024 * 1024) {
      this.notifications.warn('File Too Large', 'Document size must be between 1 byte and 5 MB.');
      input.value = '';
      return;
    }
    this.acting.set(true);
    try {
      if (this.authApi) {
        await firstValueFrom(this.authApi.ensureCsrfToken().pipe(catchError(() => of(undefined))));
      }
      await firstValueFrom(
        this.admissionsApi.uploadPublicDocument(app.id, this.trackingCode, 'SUPPLEMENTAL', file.name, file)
      );
      this.notifications.success('Document uploaded');
      await this.lookup();
    } catch (err) {
      this.notifications.error('Upload failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
      input.value = '';
    }
  }

  async previewDocument(doc: AdmissionDocument): Promise<void> {
    const app = this.detail();
    if (!app) return;
    try {
      const rawBlob = await firstValueFrom(
        this.admissionsApi.downloadPublicDocument(app.id, doc.id, this.trackingCode)
      );
      const isImage = doc.contentType.startsWith('image/') || /\.(png|jpe?g|webp)$/i.test(doc.fileName);
      const resolvedMime =
        doc.contentType && doc.contentType !== 'application/octet-stream'
          ? doc.contentType
          : isImage
            ? 'image/png'
            : 'application/pdf';
      const typedBlob = rawBlob.type === resolvedMime ? rawBlob : new Blob([rawBlob], { type: resolvedMime });

      if (this.rawObjectUrl) URL.revokeObjectURL(this.rawObjectUrl);
      this.rawObjectUrl = URL.createObjectURL(typedBlob);
      this.previewTitle.set(`${doc.documentName} (${doc.fileName})`);
      this.previewIsImage.set(isImage);
      this.previewSafeUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.rawObjectUrl));
      this.previewOpen.set(true);
    } catch (err) {
      this.notifications.error('Preview failed', parseApiError(err).detail);
    }
  }

  closePreview(next: boolean): void {
    this.previewOpen.set(next);
    if (!next && this.rawObjectUrl) {
      URL.revokeObjectURL(this.rawObjectUrl);
      this.rawObjectUrl = null;
      this.previewSafeUrl.set(null);
    }
  }
}
