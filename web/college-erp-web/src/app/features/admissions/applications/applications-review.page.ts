import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { Section } from '@core/admin/admin.models';
import { AdmissionsApiService } from '@core/admissions/admissions-api.service';
import {
  AdmissionApplicationDetail,
  AdmissionApplicationListItem,
  AdmissionCycle,
  AdmissionDocument,
  AdmissionDocumentStatus,
  AdmissionStage,
  PaymentPurpose,
  ReservationCategory
} from '@core/admissions/admissions.models';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import {
  DataTableColumn,
  DataTableComponent,
  DataTableQueryChange
} from '@shared/ui/data-table/data-table.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-applications-review-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DrawerModule,
    DialogModule,
    InputTextModule,
    InputNumberModule,
    SelectModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    DataTableComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        title="Applications Review, Verification & Enrollment"
        subtitle="Inspect submissions, verify documents, validate eligibility, issue offer letters, record fees, and confirm enrollment with Student ID generation."
      />

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <div class="flex flex-wrap items-center gap-3">
        <label for="rev-cycle-f" class="text-xs font-medium">Cycle:</label>
        <p-select
          inputId="rev-cycle-f"
          [options]="cycles()"
          optionLabel="title"
          optionValue="id"
          [(ngModel)]="cycleFilter"
          (ngModelChange)="loadApplications()"
          [showClear]="true"
          placeholder="All Cycles"
          styleClass="w-52 text-xs"
        />
        <label for="rev-stage-f" class="text-xs font-medium">Stage:</label>
        <p-select
          inputId="rev-stage-f"
          [options]="stages"
          [(ngModel)]="stageFilter"
          (ngModelChange)="loadApplications()"
          [showClear]="true"
          placeholder="All Stages"
          styleClass="w-44 text-xs"
        />
        <label for="rev-cat-f" class="text-xs font-medium">Category:</label>
        <p-select
          inputId="rev-cat-f"
          [options]="categories"
          [(ngModel)]="categoryFilter"
          (ngModelChange)="loadApplications()"
          [showClear]="true"
          placeholder="All Categories"
          styleClass="w-36 text-xs"
        />
      </div>

      <app-data-table
        title="Admission Applications"
        subtitle="Click Review on any row to open the full verification & enrollment drawer"
        [columns]="columns"
        [rows]="asRecordRows(applications())"
        [totalRecords]="total()"
        [pageSize]="10"
        [lazy]="true"
        [loading]="loading()"
        [error]="error()"
        searchPlaceholder="Search application #, name, email, or Student ID..."
        (queryChange)="loadApplications($event)"
        (retry)="loadApplications()"
      >
        <div table-actions>
          <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportExcel()" />
        </div>

        <ng-template #rowTemplate let-row>
          <td class="font-mono-code text-xs font-semibold">{{ row.applicationNumber }}</td>
          <td>
            <div class="font-medium">{{ row.fullName }}</div>
            <div class="text-xs text-[var(--text-muted)]">{{ row.email }}</div>
          </td>
          <td>
            <div>{{ row.preferredCourseName }}</div>
            <div class="text-xs text-[var(--text-muted)]">{{ row.category }}{{ row.preferredBranchName ? ' · ' + row.preferredBranchName : '' }}</div>
          </td>
          <td>
            <div>{{ row.previousPercentage }}%</div>
            @if (row.meritRank) {
              <div class="text-xs text-[var(--text-brand)]">Rank #{{ row.meritRank }} ({{ row.meritScore }})</div>
            }
          </td>
          <td><app-status-badge [label]="row.currentStage" [tone]="stageTone(row.currentStage)" /></td>
          <td>
            <div class="text-xs">App: {{ row.applicationFeePaid ? 'Paid' : 'Due' }}</div>
            <div class="text-xs">Adm: {{ row.admissionFeePaid ? 'Paid' : 'Due' }}</div>
          </td>
          <td class="font-mono-code text-xs font-semibold">{{ row.generatedStudentId || '—' }}</td>
          <td class="text-right">
            <p-button label="Review" icon="pi pi-folder-open" severity="secondary" [text]="true" size="small" (onClick)="openDetail(row.id)" />
          </td>
        </ng-template>
      </app-data-table>

      <!-- Full Application Review Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="drawerOpen()"
        (visibleChange)="drawerOpen.set($event)"
        position="right"
        [header]="detail() ? detail()!.applicationNumber + ' — Review Workspace' : 'Application Details'"
        styleClass="w-full sm:w-[44rem]"
      >
        @if (detail(); as app) {
          <div class="space-y-6 pb-8">
            <!-- Header & Badges -->
            <div class="rounded-xl bg-[var(--surface-muted)] p-4 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
              <div>
                <h3 class="text-lg font-semibold m-0">{{ app.firstName }} {{ app.lastName }}</h3>
                <p class="text-xs text-[var(--text-secondary)] m-0">
                  {{ app.preferredCourseName }}{{ app.preferredBranchName ? ' (' + app.preferredBranchName + ')' : '' }} · {{ app.category }}
                </p>
              </div>
              <div class="flex flex-wrap gap-2">
                <app-status-badge [label]="app.currentStage" [tone]="stageTone(app.currentStage)" />
                @if (app.generatedStudentId) {
                  <app-status-badge [label]="app.generatedStudentId" tone="success" />
                }
              </div>
            </div>

            <!-- Eligibility Controls -->
            @if (canReview()) {
              <section class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-3">
                <div class="flex items-center justify-between flex-wrap gap-2">
                  <div>
                    <h4 class="text-sm font-semibold m-0">Eligibility Verification</h4>
                    <p class="text-xs text-[var(--text-secondary)] m-0">
                      Qualification: {{ app.previousPercentage }}% · Entrance Score: {{ app.entranceExamScore ?? 'N/A' }}
                    </p>
                  </div>
                  <app-status-badge
                    [label]="app.isEligible === true ? 'Eligible' : app.isEligible === false ? 'Ineligible' : 'Pending'"
                    [tone]="app.isEligible === true ? 'success' : app.isEligible === false ? 'danger' : 'warning'"
                  />
                </div>
                @if (app.eligibilityNotes) {
                  <p class="text-xs text-[var(--text-secondary)] m-0">{{ app.eligibilityNotes }}</p>
                }
                <div class="flex flex-wrap gap-2">
                  <p-button label="Auto-Validate Eligibility" icon="pi pi-check-square" size="small" [loading]="acting()" (onClick)="evaluateEligibility(null)" />
                  <p-button label="Mark Eligible" severity="success" [outlined]="true" size="small" [loading]="acting()" (onClick)="evaluateEligibility(true)" />
                  <p-button label="Mark Ineligible" severity="danger" [outlined]="true" size="small" [loading]="acting()" (onClick)="evaluateEligibility(false)" />
                </div>
              </section>
            }

            <!-- Documents Verification & Preview -->
            <section class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-3">
              <div class="flex items-center justify-between flex-wrap gap-2">
                <h4 class="text-sm font-semibold m-0">Submitted Documents ({{ app.documents.length }})</h4>
                @if (canReview()) {
                  <span class="text-[11px] text-[var(--text-muted)]">PDF, PNG, JPG, WEBP · Max 5 MB</span>
                }
              </div>

              @if (canReview()) {
                <div class="rounded-lg border border-dashed border-[var(--border-default)] bg-[var(--surface-subtle)] p-3 grid grid-cols-1 sm:grid-cols-12 gap-2 items-end">
                  <div class="sm:col-span-4 space-y-1">
                    <label for="rev-doc-name" class="block text-[11px] font-semibold">Document Label</label>
                    <input
                      id="rev-doc-name"
                      type="text"
                      pInputText
                      [(ngModel)]="uploadDocName"
                      placeholder="e.g. Official Transcript"
                      class="w-full text-xs"
                    />
                  </div>
                  <div class="sm:col-span-3 space-y-1">
                    <label for="rev-doc-type" class="block text-[11px] font-semibold">Code</label>
                    <input
                      id="rev-doc-type"
                      type="text"
                      pInputText
                      [(ngModel)]="uploadDocType"
                      placeholder="TRANSCRIPT"
                      class="w-full text-xs font-mono-code"
                    />
                  </div>
                  <div class="sm:col-span-5 space-y-1">
                    <label for="rev-doc-file" class="block text-[11px] font-semibold">Upload Document</label>
                    <input
                      id="rev-doc-file"
                      type="file"
                      accept=".pdf,.png,.jpg,.jpeg,.webp"
                      [disabled]="uploadingDoc()"
                      (change)="uploadApplicationDoc($event)"
                      class="block w-full text-xs text-[var(--text-secondary)] file:mr-2 file:py-1 file:px-2.5 file:rounded-md file:border-0 file:bg-[var(--tint-indigo-bg)] file:text-[var(--tint-indigo-text)] file:font-semibold cursor-pointer"
                    />
                  </div>
                </div>
              }

              @if (app.documents.length === 0) {
                <p class="text-xs text-[var(--text-muted)] m-0">No documents uploaded yet. Applicants or reviewers can attach files above.</p>
              } @else {
                <div class="space-y-2">
                  @for (doc of app.documents; track doc.id) {
                    <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2">
                      <div class="min-w-0">
                        <div class="text-xs font-semibold">{{ doc.documentName }} ({{ doc.fileName }})</div>
                        <div class="text-[11px] text-[var(--text-muted)]">{{ doc.status }}{{ doc.verificationRemarks ? ' — ' + doc.verificationRemarks : '' }}</div>
                      </div>
                      <div class="flex items-center gap-1 shrink-0">
                        <p-button icon="pi pi-eye" severity="secondary" [text]="true" size="small" ariaLabel="Preview" (onClick)="previewDoc(doc)" />
                        @if (canReview()) {
                          <p-button label="Verify" severity="success" [text]="true" size="small" (onClick)="verifyDoc(doc, 'Verified')" />
                          <p-button label="Reject" severity="danger" [text]="true" size="small" (onClick)="verifyDoc(doc, 'Rejected')" />
                        }
                      </div>
                    </div>
                  }
                </div>
              }
            </section>

            <!-- Approval Decision & Offer Letter -->
            @if (canReview()) {
              <section class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-3">
                <h4 class="text-sm font-semibold m-0">Approval & Offer Letter</h4>
                <div class="space-y-1.5">
                  <label for="rev-remarks" class="block text-xs font-medium">Review Remarks / Rejection Reason</label>
                  <input id="rev-remarks" type="text" pInputText [(ngModel)]="decisionRemarks" placeholder="Optional approval or rejection notes" class="w-full text-xs" />
                </div>
                <div class="flex flex-wrap gap-2">
                  <p-button label="Approve Admission" icon="pi pi-check" severity="success" size="small" [loading]="acting()" (onClick)="decide(true)" />
                  <p-button label="Reject" icon="pi pi-times" severity="danger" [outlined]="true" size="small" [loading]="acting()" (onClick)="decide(false)" />
                  <p-button label="Issue Offer Letter" icon="pi pi-envelope" severity="info" size="small" [loading]="acting()" (onClick)="issueOffer()" />
                </div>
                @if (app.offerLetter; as off) {
                  <div class="text-xs rounded-lg bg-indigo-500/10 p-2.5 flex flex-wrap items-center justify-between gap-2">
                    <div>Latest Offer: <strong>{{ off.offerNumber }}</strong> — Status: <strong>{{ off.status }}</strong></div>
                    <p-button label="Print / View Offer Letter" icon="pi pi-file-pdf" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openAdmissionOfferLetter(app, off)" />
                  </div>
                }
              </section>
            }

            <!-- Payments & Final Enrollment Confirmation -->
            @if (canEnroll()) {
              <section class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-4">
                <h4 class="text-sm font-semibold m-0">Fee Recording & Final Enrollment</h4>
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-2 items-end">
                  <div class="space-y-1">
                    <label for="adm-pay-purpose" class="block text-xs font-medium">Fee Purpose</label>
                    <p-select inputId="adm-pay-purpose" [options]="paymentPurposes" [(ngModel)]="payPurpose" styleClass="w-full text-xs" />
                  </div>
                  <div class="space-y-1">
                    <label for="adm-pay-amt" class="block text-xs font-medium">Amount</label>
                    <p-inputNumber inputId="adm-pay-amt" [(ngModel)]="payAmount" [min]="1" styleClass="w-full text-xs" />
                  </div>
                  <p-button label="Record Payment" icon="pi pi-wallet" severity="secondary" [outlined]="true" size="small" [loading]="acting()" (onClick)="recordPayment()" />
                </div>

                @if (app.payments.length > 0) {
                  <div class="space-y-1.5 pt-2 border-t border-[var(--border-subtle)]">
                    @for (pay of app.payments; track pay.id) {
                      <div class="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-[var(--surface-muted)] px-3 py-2 text-xs">
                        <div>
                          <span class="font-mono-code font-semibold">{{ pay.receiptNumber }}</span>
                          <span class="ml-2">{{ pay.purpose }} · ₹{{ pay.amount | number: '1.0-2' }}</span>
                        </div>
                        <p-button label="Print Receipt" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openAdmissionPaymentReceipt(app, pay)" />
                      </div>
                    }
                  </div>
                }

                @if (app.currentStage !== 'Enrolled') {
                  <div class="pt-3 border-t border-[var(--border-subtle)] flex flex-col sm:flex-row sm:items-end gap-3">
                    <div class="flex-1 space-y-1">
                      <label for="adm-enroll-sec" class="block text-xs font-medium">Assign Section (optional)</label>
                      <p-select
                        inputId="adm-enroll-sec"
                        [options]="sections()"
                        optionLabel="name"
                        optionValue="id"
                        [(ngModel)]="enrollSectionId"
                        [showClear]="true"
                        placeholder="Select student section"
                        styleClass="w-full text-xs"
                      />
                    </div>
                    <p-button
                      label="Confirm Enrollment & Generate Student ID"
                      icon="pi pi-verified"
                      [loading]="acting()"
                      (onClick)="confirmEnrollment()"
                    />
                  </div>
                } @else {
                  <div class="rounded-lg bg-emerald-500/15 p-3 text-xs text-emerald-700 dark:text-emerald-300">
                    Enrolled with Student ID: <strong class="font-mono-code">{{ app.generatedStudentId }}</strong>
                  </div>
                }
              </section>
            }

            <!-- Audit Timeline -->
            <section class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-2.5">
              <h4 class="text-sm font-semibold m-0">Application History Timeline</h4>
              @for (h of app.timeline; track h.id) {
                <div class="text-xs border-l-2 border-indigo-500/40 pl-3 py-0.5">
                  <div class="font-semibold">{{ h.action }}</div>
                  @if (h.remarks) {
                    <div class="text-[var(--text-secondary)]">{{ h.remarks }}</div>
                  }
                  <div class="text-[var(--text-muted)]">{{ h.occurredAtUtc | date: 'medium' }} · {{ h.actorName }}</div>
                </div>
              }
            </section>
          </div>
        }
      </p-drawer>

      <!-- Document Preview Dialog -->
      <p-dialog [maximizable]="true" [dismissableMask]="true" appendTo="body" [visible]="previewOpen()" (visibleChange)="closePreview($event)" [header]="previewTitle()" [modal]="true" [style]="{ width: '56rem', maxWidth: '94vw' }">
        @if (previewSafeUrl()) {
          @if (previewIsImage()) {
            <img [src]="previewSafeUrl()!" [alt]="previewTitle()" class="max-h-[70vh] mx-auto rounded-lg" />
          } @else {
            <iframe [src]="previewSafeUrl()!" title="Applicant Document Preview" class="w-full h-[70vh] rounded-lg border border-[var(--border-subtle)]"></iframe>
          }
        }
      </p-dialog>
    </div>
  `
})
export class ApplicationsReviewPage implements OnInit {
  private readonly admissionsApi = inject(AdmissionsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly notifications = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected readonly cycles = signal<AdmissionCycle[]>([]);
  protected readonly sections = signal<Section[]>([]);
  protected readonly applications = signal<AdmissionApplicationListItem[]>([]);
  protected readonly total = signal(0);
  protected readonly loading = signal(false);
  protected readonly acting = signal(false);
  protected readonly uploadingDoc = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected uploadDocType = 'TRANSCRIPT';
  protected uploadDocName = 'Official Document';

  protected cycleFilter: string | null = null;
  protected stageFilter: AdmissionStage | null = null;
  protected categoryFilter: ReservationCategory | null = null;
  private query: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'desc' };

  protected readonly drawerOpen = signal(false);
  protected readonly detail = signal<AdmissionApplicationDetail | null>(null);

  protected decisionRemarks = '';
  protected payPurpose: PaymentPurpose = 'AdmissionFee';
  protected payAmount = 500;
  protected enrollSectionId: string | null = null;

  protected readonly previewOpen = signal(false);
  protected readonly previewTitle = signal('Document Preview');
  protected readonly previewSafeUrl = signal<SafeResourceUrl | null>(null);
  protected readonly previewIsImage = signal(false);
  private rawObjectUrl: string | null = null;

  protected readonly stages: AdmissionStage[] = [
    'Submitted', 'Verification', 'EligibilityReview', 'MeritSelection', 'CounselingScheduled',
    'SeatAllocated', 'Waitlisted', 'Approved', 'OfferIssued', 'FeePaid', 'Enrolled', 'Rejected'
  ];
  protected readonly categories: ReservationCategory[] = ['General', 'OBC', 'SC', 'ST', 'EWS', 'Management', 'NRI', 'PWD'];
  protected readonly paymentPurposes: PaymentPurpose[] = ['ApplicationFee', 'AdmissionFee', 'SeatAcceptanceFee'];

  protected readonly columns: DataTableColumn[] = [
    { field: 'applicationNumber', header: 'App #', sortable: true },
    { field: 'fullName', header: 'Applicant', sortable: true },
    { field: 'preferredCourseName', header: 'Course & Category' },
    { field: 'meritScore', header: 'Scores & Rank', sortable: true },
    { field: 'currentStage', header: 'Stage' },
    { field: 'applicationFeePaid', header: 'Fees' },
    { field: 'generatedStudentId', header: 'Student ID' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  protected canReview(): boolean {
    return this.auth.hasPermission('admissions.review');
  }

  protected canEnroll(): boolean {
    return this.auth.hasPermission('admissions.enroll');
  }

  protected asRecordRows<T>(items: T[]): Record<string, unknown>[] {
    return items as unknown as Record<string, unknown>[];
  }

  protected stageTone(stage: string): 'success' | 'warning' | 'danger' | 'info' | 'neutral' {
    if (stage === 'Enrolled' || stage === 'Approved' || stage === 'FeePaid') return 'success';
    if (stage === 'Rejected' || stage === 'Withdrawn') return 'danger';
    if (stage === 'Waitlisted') return 'warning';
    return 'info';
  }

  async onCollegeChanged(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    try {
      const [cycleList, secRes] = await Promise.all([
        firstValueFrom(this.admissionsApi.getCycles(collegeId)),
        firstValueFrom(this.adminApi.getSections({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.cycles.set(cycleList);
      this.sections.set(secRes.items);
    } catch {
      this.cycles.set([]);
    }
    await this.loadApplications();
  }

  async loadApplications(change?: DataTableQueryChange): Promise<void> {
    if (change) this.query = change;
    this.loading.set(true);
    this.error.set(null);
    try {
      const res = await firstValueFrom(
        this.admissionsApi.getApplications({
          ...this.query,
          collegeId: this.context.selectedCollegeId(),
          admissionCycleId: this.cycleFilter,
          stage: this.stageFilter,
          category: this.categoryFilter
        })
      );
      this.applications.set(res.items);
      this.total.set(res.totalCount);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async openDetail(id: string): Promise<void> {
    try {
      const d = await firstValueFrom(this.admissionsApi.getApplicationDetail(id, this.context.selectedCollegeId()));
      this.detail.set(d);
      this.payAmount = d.requiredAdmissionFee || 500;
      this.drawerOpen.set(true);
    } catch (err) {
      this.notifications.error('Load failed', parseApiError(err).detail);
    }
  }

  async evaluateEligibility(overrideEligible: boolean | null): Promise<void> {
    const app = this.detail();
    if (!app) return;
    this.acting.set(true);
    try {
      this.detail.set(
        await firstValueFrom(
          this.admissionsApi.evaluateEligibility(app.id, {
            collegeId: this.context.selectedCollegeId(),
            overrideEligible,
            notes: this.decisionRemarks || null
          })
        )
      );
      this.notifications.success('Eligibility evaluated');
      await this.loadApplications();
    } catch (err) {
      this.notifications.error('Evaluation failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async uploadApplicationDoc(event: Event): Promise<void> {
    const app = this.detail();
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!app || !file) return;

    const extOk = /\.(pdf|png|jpe?g|webp)$/i.test(file.name);
    if (!extOk) {
      this.notifications.warn('Unsupported File', 'Only PDF, PNG, JPG, JPEG, and WEBP files are permitted.');
      input.value = '';
      return;
    }
    if (file.size <= 0 || file.size > 5 * 1024 * 1024) {
      this.notifications.warn('File Too Large', 'Document size must be between 1 byte and 5 MB.');
      input.value = '';
      return;
    }

    this.uploadingDoc.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.uploadAdminDocument(
          app.id,
          this.uploadDocType.trim() || 'SUPPLEMENTAL',
          this.uploadDocName.trim() || file.name,
          file,
          this.context.selectedCollegeId()
        )
      );
      this.notifications.success('Document Uploaded', `${file.name} attached to ${app.applicationNumber}.`);
      await this.openDetail(app.id);
      await this.loadApplications();
    } catch (err) {
      this.notifications.error('Upload failed', parseApiError(err).detail);
    } finally {
      this.uploadingDoc.set(false);
      input.value = '';
    }
  }

  async verifyDoc(doc: AdmissionDocument, status: AdmissionDocumentStatus): Promise<void> {
    const app = this.detail();
    if (!app) return;
    try {
      await firstValueFrom(
        this.admissionsApi.verifyDocument(doc.id, {
          collegeId: this.context.selectedCollegeId(),
          status,
          remarks: status === 'Verified' ? 'Verified by Admissions Reviewer' : 'Rejected by Reviewer'
        })
      );
      this.notifications.success(`Document marked ${status}`);
      await this.openDetail(app.id);
    } catch (err) {
      this.notifications.error('Document update failed', parseApiError(err).detail);
    }
  }

  async previewDoc(doc: AdmissionDocument): Promise<void> {
    try {
      const rawBlob = await firstValueFrom(
        this.admissionsApi.downloadDocument(doc.id, this.context.selectedCollegeId())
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

  async decide(approve: boolean): Promise<void> {
    const app = this.detail();
    if (!app) return;
    this.acting.set(true);
    try {
      this.detail.set(
        await firstValueFrom(
          this.admissionsApi.decideApplication(app.id, {
            collegeId: this.context.selectedCollegeId(),
            approve,
            remarks: this.decisionRemarks || null
          })
        )
      );
      this.notifications.success(approve ? 'Admission approved' : 'Application rejected');
      await this.loadApplications();
    } catch (err) {
      this.notifications.error('Decision failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async issueOffer(): Promise<void> {
    const app = this.detail();
    if (!app) return;
    this.acting.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.issueOfferLetter(app.id, {
          collegeId: this.context.selectedCollegeId(),
          validDays: 14
        })
      );
      this.notifications.success(
        'Provisional Offer Letter Issued',
        `Offer letter details emailed to ${app.email}.`
      );
      await this.openDetail(app.id);
      await this.loadApplications();
    } catch (err) {
      this.notifications.error('Offer issuance failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async recordPayment(): Promise<void> {
    const app = this.detail();
    if (!app) return;
    this.acting.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.recordAdminPayment(app.id, {
          collegeId: this.context.selectedCollegeId(),
          purpose: this.payPurpose,
          amount: this.payAmount,
          paymentMethod: 'InstitutionalDesk',
          transactionReference: `DESK-${Date.now().toString().slice(-6)}`
        })
      );
      this.notifications.success('Payment recorded');
      await this.openDetail(app.id);
      await this.loadApplications();
    } catch (err) {
      this.notifications.error('Payment failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async confirmEnrollment(): Promise<void> {
    const app = this.detail();
    if (!app) return;
    this.acting.set(true);
    try {
      const enrolled = await firstValueFrom(
        this.admissionsApi.confirmEnrollment(app.id, {
          collegeId: this.context.selectedCollegeId(),
          sectionId: this.enrollSectionId,
          remarks: 'Confirmed via Admissions Review Workspace'
        })
      );
      this.notifications.success(
        'Enrollment Confirmed!',
        `Student ID ${enrolled.studentIdNumber} generated. Admission confirmation & Student Portal login setup emailed to ${app.email}.`
      );
      await this.openDetail(app.id);
      await this.loadApplications();
    } catch (err) {
      this.notifications.error('Enrollment failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async exportExcel(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.admissionsApi.exportApplications({
          ...this.query,
          collegeId: this.context.selectedCollegeId(),
          admissionCycleId: this.cycleFilter,
          stage: this.stageFilter,
          category: this.categoryFilter
        })
      );
      this.adminApi.downloadBlob(blob, 'admission-applications.xlsx');
    } catch (err) {
      this.notifications.error('Export failed', parseApiError(err).detail);
    }
  }
}
