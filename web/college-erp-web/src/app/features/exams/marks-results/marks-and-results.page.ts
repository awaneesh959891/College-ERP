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
import { ExamsApiService } from '@core/exams/exams-api.service';
import {
  ExamCycleListItem,
  ExamResultAuditLog,
  ExamResultVersion,
  ExamScheduleSlot,
  MarksGridRow,
  RevaluationRequest,
  StudentBacklog,
  StudentSemesterResult
} from '@core/exams/exams.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-marks-and-results-page',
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
        eyebrow="Assessment, Verification & Immutability"
        title="Marks Entry, Results & Revaluations"
        subtitle="Enter internal/practical/external marks, verify and approve registers, publish locked versioned results, manage revaluations & clear backlogs via supplementary exams."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Verify All" icon="pi pi-check" severity="secondary" [outlined]="true" size="small" (onClick)="verifyAll()" />
          <p-button label="Approve All" icon="pi pi-verified" severity="secondary" [outlined]="true" size="small" (onClick)="approveAll()" />
          <p-button label="Publish Cycle Results" icon="pi pi-lock" severity="success" size="small" (onClick)="publishCycle()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      <div class="flex flex-wrap items-center gap-3 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
        <label for="mr-cycle" class="text-xs font-semibold uppercase tracking-wide text-[var(--text-muted)]">Cycle</label>
        <p-select inputId="mr-cycle" [options]="cycles()" optionLabel="name" optionValue="id" [(ngModel)]="selectedCycleId" (ngModelChange)="onCycleChange()" placeholder="Select cycle..." styleClass="w-64" />
        <label for="mr-slot" class="text-xs font-semibold uppercase tracking-wide text-[var(--text-muted)]">Subject Slot</label>
        <p-select inputId="mr-slot" [options]="slots()" optionLabel="subjectName" optionValue="id" [(ngModel)]="selectedSlotId" (ngModelChange)="loadGrid()" placeholder="Select subject slot..." styleClass="w-64" />
      </div>

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && rows().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        <p-tabs [(value)]="activeTab">
          <p-tablist>
            <p-tab value="grid">Marks-Entry Grid ({{ rows().length }})</p-tab>
            <p-tab value="results">Published Results & Versions ({{ results().length }})</p-tab>
            <p-tab value="reval">Revaluations ({{ revaluations().length }})</p-tab>
            <p-tab value="backlogs">Backlogs & Supplementary ({{ backlogs().length }})</p-tab>
          </p-tablist>

          <p-tabpanels>
            <p-tabpanel value="grid">
              <div class="space-y-4 pt-2">
                @if (rows().length === 0) {
                  <app-empty-state title="No students in exam slot" description="Select a scheduled exam slot with enrolled students to enter marks." icon="pi pi-table" />
                } @else {
                  <div class="overflow-x-auto rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)]">
                    <table class="w-full text-xs text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] bg-[var(--surface-muted)]/40 text-[11px] uppercase tracking-wide text-[var(--text-muted)]">
                          <th class="p-3">Student</th>
                          <th class="p-3">Internal</th>
                          <th class="p-3">Practical</th>
                          <th class="p-3">External</th>
                          <th class="p-3">Absent</th>
                          <th class="p-3">Total / Grade</th>
                          <th class="p-3">Workflow Status</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (r of rows(); track r.studentId) {
                          <tr class="border-b border-[var(--border-subtle)]/60">
                            <td class="p-3">
                              <div class="font-semibold text-[var(--text-primary)]">{{ r.studentName }}</div>
                              <div class="text-[var(--text-muted)] font-mono">{{ r.studentIdNumber }}</div>
                            </td>
                            <td class="p-3"><input type="number" pInputText [(ngModel)]="r.internalMarks" [disabled]="r.isLocked" class="w-20" [attr.aria-label]="'Internal marks for ' + r.studentName" /></td>
                            <td class="p-3"><input type="number" pInputText [(ngModel)]="r.practicalMarks" [disabled]="r.isLocked" class="w-20" [attr.aria-label]="'Practical marks for ' + r.studentName" /></td>
                            <td class="p-3"><input type="number" pInputText [(ngModel)]="r.externalMarks" [disabled]="r.isLocked" class="w-20" [attr.aria-label]="'External marks for ' + r.studentName" /></td>
                            <td class="p-3"><p-checkbox [(ngModel)]="r.isAbsent" [binary]="true" [disabled]="r.isLocked" [inputId]="'abs-' + r.studentId" /></td>
                            <td class="p-3 font-mono font-semibold">{{ r.totalMarks }} / {{ r.maxMarks }} · {{ r.letterGrade }} ({{ r.gradePoints }})</td>
                            <td class="p-3">
                              <div class="flex items-center gap-1.5">
                                <app-status-badge [label]="r.status" [tone]="markStatusTone(r.status)" />
                                @if (r.isLocked) {
                                  <i class="pi pi-lock text-emerald-600 dark:text-emerald-300" title="Locked & Immutable"></i>
                                }
                              </div>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                  <div class="flex justify-end gap-2">
                    <p-button label="Save Draft Marks" severity="secondary" [outlined]="true" size="small" (onClick)="saveMarks(false)" />
                    <p-button label="Submit Marks for Verification" icon="pi pi-send" size="small" (onClick)="saveMarks(true)" />
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="results">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-5 pt-2">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Published Semester Results ({{ results().length }})</h3>
                  @for (res of results(); track res.id) {
                    <div class="p-3 rounded-xl border border-[var(--border-subtle)] text-xs flex items-center justify-between gap-2">
                      <div>
                        <div class="font-semibold text-[var(--text-primary)]">{{ res.studentName }} · {{ res.gradeCardNumber }}</div>
                        <div class="text-[var(--text-muted)]">SGPA {{ res.semesterGpa }} · CGPA {{ res.cumulativeGpa }} · Earned {{ res.totalCreditsEarned }}/{{ res.totalCreditsAttempted }}</div>
                      </div>
                      <app-status-badge [label]="res.overallOutcome" [tone]="res.overallOutcome === 'Pass' ? 'success' : 'danger'" />
                    </div>
                  }
                </div>

                <div class="space-y-4">
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-2.5">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Result Version History ({{ versions().length }})</h3>
                    @for (v of versions(); track v.id) {
                      <div class="p-2.5 rounded-xl border border-[var(--border-subtle)] text-xs flex justify-between">
                        <span><strong>v{{ v.versionNumber }}</strong> · {{ v.triggerReason }}</span>
                        <span class="font-mono text-[var(--text-muted)]">Pass {{ v.passCount }} / Fail {{ v.failCount }} · Avg SGPA {{ v.averageSgpa }}</span>
                      </div>
                    }
                  </div>

                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-2.5">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Immutability & Audit Trail ({{ auditLogs().length }})</h3>
                    <div class="max-h-60 overflow-y-auto space-y-1.5">
                      @for (log of auditLogs(); track log.id) {
                        <div class="p-2.5 rounded-lg bg-[var(--surface-muted)]/40 text-xs">
                          <div class="flex justify-between font-semibold">
                            <span>{{ log.actionType }} (v{{ log.resultVersionNumber }})</span>
                            <span class="text-[var(--text-muted)]">{{ log.performedAtUtc | date: 'short' }}</span>
                          </div>
                          <div class="text-[var(--text-muted)]">{{ log.reason }} · by {{ log.performedBy }}</div>
                        </div>
                      }
                    </div>
                  </div>
                </div>
              </div>
            </p-tabpanel>

            <p-tabpanel value="reval">
              <div class="space-y-2.5 pt-2">
                @for (rev of revaluations(); track rev.id) {
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
                    <div>
                      <div class="flex items-center gap-2">
                        <span class="text-xs font-mono text-[var(--text-muted)]">{{ rev.requestNumber }}</span>
                        <span class="text-sm font-semibold text-[var(--text-primary)]">{{ rev.studentName }} · {{ rev.subjectName }}</span>
                        <app-status-badge [label]="rev.status" [tone]="rev.status === 'MarksRevised' ? 'success' : 'warning'" />
                      </div>
                      <div class="text-xs text-[var(--text-muted)]">Original {{ rev.originalTotalMarks }} → Revised {{ rev.revisedTotalMarks ?? 'Pending' }} · Reason: {{ rev.reason }}</div>
                    </div>
                    @if (rev.status === 'Submitted' || rev.status === 'UnderReview') {
                      <p-button label="Review Revaluation" icon="pi pi-pencil" size="small" (onClick)="openReviewModal(rev)" />
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="backlogs">
              <div class="space-y-2.5 pt-2">
                @for (bl of backlogs(); track bl.id) {
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3 text-xs">
                    <div>
                      <div class="flex items-center gap-2">
                        <span class="text-sm font-semibold text-[var(--text-primary)]">{{ bl.studentName }} ({{ bl.studentIdNumber }})</span>
                        <app-status-badge [label]="bl.status" [tone]="bl.status === 'Cleared' ? 'success' : bl.status === 'RegisteredSupplementary' ? 'info' : 'danger'" />
                      </div>
                      <div class="text-[var(--text-muted)]">{{ bl.subjectCode }} · {{ bl.subjectName }} · Original: {{ bl.originalExamCycleName }} · Attempts {{ bl.attemptCount }}</div>
                    </div>
                    @if (bl.status === 'Open' && selectedCycleId) {
                      <p-button label="Register to Current Cycle" icon="pi pi-refresh" severity="secondary" [outlined]="true" size="small" (onClick)="registerSupp(bl.id)" />
                    }
                  </div>
                }
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="reviewModalOpen" header="Review Revaluation Request" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="['MarksRevised', 'NoChange', 'Rejected']" [(ngModel)]="revReviewForm.outcomeStatus" styleClass="w-full" />
          @if (revReviewForm.outcomeStatus === 'MarksRevised') {
            <div class="grid grid-cols-3 gap-2">
              <div><label for="rv-i" class="text-[11px] text-[var(--text-muted)]">Revised Int</label><input id="rv-i" type="number" pInputText [(ngModel)]="revReviewForm.revisedInternalMarks" class="w-full" /></div>
              <div><label for="rv-p" class="text-[11px] text-[var(--text-muted)]">Revised Prac</label><input id="rv-p" type="number" pInputText [(ngModel)]="revReviewForm.revisedPracticalMarks" class="w-full" /></div>
              <div><label for="rv-e" class="text-[11px] text-[var(--text-muted)]">Revised Ext</label><input id="rv-e" type="number" pInputText [(ngModel)]="revReviewForm.revisedExternalMarks" class="w-full" /></div>
            </div>
          }
          <textarea pTextarea rows="2" [(ngModel)]="revReviewForm.reviewerNotes" placeholder="Revaluation board remarks *" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="reviewModalOpen = false" />
            <p-button label="Submit Decision" icon="pi pi-check" (onClick)="submitReview()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class MarksAndResultsPage implements OnInit {
  private readonly api = inject(ExamsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected activeTab = 'grid';
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly cycles = signal<ExamCycleListItem[]>([]);
  protected readonly slots = signal<ExamScheduleSlot[]>([]);
  protected readonly rows = signal<MarksGridRow[]>([]);
  protected readonly results = signal<StudentSemesterResult[]>([]);
  protected readonly versions = signal<ExamResultVersion[]>([]);
  protected readonly auditLogs = signal<ExamResultAuditLog[]>([]);
  protected readonly revaluations = signal<RevaluationRequest[]>([]);
  protected readonly backlogs = signal<StudentBacklog[]>([]);

  protected selectedCycleId: string | null = null;
  protected selectedSlotId: string | null = null;

  protected reviewModalOpen = false;
  private reviewingId = '';
  protected revReviewForm = {
    outcomeStatus: 'MarksRevised' as 'MarksRevised' | 'NoChange' | 'Rejected',
    revisedInternalMarks: 25,
    revisedPracticalMarks: 0,
    revisedExternalMarks: 55,
    reviewerNotes: ''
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
      const [cyc, rev, bl] = await Promise.all([
        firstValueFrom(this.api.getExamCycles({ collegeId, pageSize: 50 })),
        firstValueFrom(this.api.getRevaluations(collegeId)),
        firstValueFrom(this.api.getBacklogs(collegeId))
      ]);
      this.cycles.set(cyc.items);
      this.revaluations.set(rev);
      this.backlogs.set(bl);

      if (!this.selectedCycleId && cyc.items.length > 0) {
        this.selectedCycleId = cyc.items[0].id;
      }
      if (this.selectedCycleId) {
        await this.onCycleChange();
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async onCycleChange(): Promise<void> {
    if (!this.selectedCycleId) return;
    const cid = this.context.selectedCollegeId();
    const [det, res, vers, logs] = await Promise.all([
      firstValueFrom(this.api.getExamCycleDetail(this.selectedCycleId, cid)),
      firstValueFrom(this.api.getCycleResults(this.selectedCycleId, cid)),
      firstValueFrom(this.api.getResultVersions(this.selectedCycleId, cid)),
      firstValueFrom(this.api.getResultAuditLogs(this.selectedCycleId, cid))
    ]);

    this.slots.set(det.slots);
    this.results.set(res);
    this.versions.set(vers);
    this.auditLogs.set(logs);
    this.selectedSlotId = det.slots[0]?.id ?? null;
    if (this.selectedSlotId) {
      await this.loadGrid();
    } else {
      this.rows.set([]);
    }
  }

  async loadGrid(): Promise<void> {
    if (!this.selectedSlotId) return;
    const rows = await firstValueFrom(this.api.getMarksGrid(this.selectedSlotId, this.context.selectedCollegeId()));
    this.rows.set(rows);
  }

  async saveMarks(submitForVerification: boolean): Promise<void> {
    if (!this.selectedSlotId) return;
    try {
      const updated = await firstValueFrom(
        this.api.batchEnterMarks({
          collegeId: this.context.selectedCollegeId(),
          examScheduleSlotId: this.selectedSlotId,
          submitForVerification,
          entries: this.rows().map((r) => ({
            studentId: r.studentId,
            internalMarks: r.internalMarks,
            practicalMarks: r.practicalMarks,
            externalMarks: r.externalMarks,
            graceMarks: r.graceMarks,
            isAbsent: r.isAbsent,
            remarks: r.remarks
          }))
        })
      );
      this.rows.set(updated);
      this.toast.success(submitForVerification ? 'Submitted' : 'Saved', 'Examination marks updated.');
    } catch (err) {
      this.toast.error('Blocked / Failed', parseApiError(err).detail);
    }
  }

  async verifyAll(): Promise<void> {
    if (!this.selectedSlotId) return;
    const updated = await firstValueFrom(
      this.api.verifyMarks({ collegeId: this.context.selectedCollegeId(), examScheduleSlotId: this.selectedSlotId })
    );
    this.rows.set(updated);
    this.toast.success('Verified', 'Marks verified cleanly.');
  }

  async approveAll(): Promise<void> {
    if (!this.selectedSlotId) return;
    const updated = await firstValueFrom(
      this.api.approveMarks({ collegeId: this.context.selectedCollegeId(), examScheduleSlotId: this.selectedSlotId })
    );
    this.rows.set(updated);
    this.toast.success('Approved', 'Marks approved for result publication.');
  }

  async publishCycle(): Promise<void> {
    if (!this.selectedCycleId) return;
    try {
      const ver = await firstValueFrom(
        this.api.publishResults(this.selectedCycleId, { collegeId: this.context.selectedCollegeId(), triggerReason: 'Official Result Publication' })
      );
      this.toast.success('Results Published', `Version v${ver.versionNumber} published & locked (${ver.studentsPublishedCount} students).`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Publish Failed', parseApiError(err).detail);
    }
  }

  openReviewModal(rev: RevaluationRequest): void {
    this.reviewingId = rev.id;
    this.reviewModalOpen = true;
  }

  async submitReview(): Promise<void> {
    await firstValueFrom(
      this.api.reviewRevaluation(this.reviewingId, {
        collegeId: this.context.selectedCollegeId(),
        ...this.revReviewForm
      })
    );
    this.reviewModalOpen = false;
    this.toast.success('Revaluation Processed', 'Result version history and student CGPA updated.');
    await this.loadAll();
  }

  async registerSupp(backlogId: string): Promise<void> {
    if (!this.selectedCycleId) return;
    await firstValueFrom(
      this.api.registerSupplementary(backlogId, {
        collegeId: this.context.selectedCollegeId(),
        supplementaryExamCycleId: this.selectedCycleId
      })
    );
    this.toast.success('Registered', 'Backlog registered for supplementary attempt.');
    await this.loadAll();
  }

  protected markStatusTone(status: string): BadgeTone {
    switch (status) {
      case 'Published':
        return 'success';
      case 'Approved':
      case 'Verified':
        return 'info';
      default:
        return 'warning';
    }
  }
}
