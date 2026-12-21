import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { ExamsApiService } from '@core/exams/exams-api.service';
import { ExamHallTicket, StudentTranscript } from '@core/exams/exams.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-grade-card-transcript-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DialogModule,
    TextareaModule,
    PageHeaderComponent,
    MetricCardComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Official Grade Cards, Hall Tickets & Transcript"
        title="Printable Grade Cards & Transcripts"
        subtitle="Download verified hall tickets, print official semester grade cards with GPA/CGPA breakdowns & request post-result revaluation."
      >
        <p-button label="Print Official Transcript" icon="pi pi-print" size="small" (onClick)="printPage()" />
      </app-page-header>

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !transcript()) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (transcript(); as tr) {
          @if (!tr.studentId || tr.studentId === '00000000-0000-0000-0000-000000000000') {
            <app-empty-state title="No linked student transcript" description="Sign in with a linked student account to inspect official grade cards and hall tickets." icon="pi pi-id-card" />
          } @else {
            <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <app-metric-card label="Cumulative GPA (CGPA)" [value]="'' + tr.cumulativeGpa" [hint]="tr.studentIdNumber + ' · ' + tr.courseName" icon="pi pi-star" />
              <app-metric-card label="Credits Earned" [value]="tr.totalCreditsEarned + ' / ' + tr.totalCreditsAttempted" hint="Official verified transcript" icon="pi pi-book" />
              <app-metric-card label="Active Backlogs" [value]="'' + tr.activeBacklogsCount" [hint]="tr.gradeCards.length + ' semester grade card(s)'" icon="pi pi-exclamation-triangle" />
            </div>

            @if (hallTickets().length > 0) {
              <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">My Examination Hall Tickets</h3>
                <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                  @for (ht of hallTickets(); track ht.id) {
                    <div class="p-4 rounded-xl border border-[var(--border-subtle)] space-y-2 text-xs">
                      <div class="flex items-center justify-between">
                        <span class="font-mono font-semibold text-[var(--text-primary)]">{{ ht.ticketNumber }} (v{{ ht.documentVersion ?? 1 }})</span>
                        <app-status-badge
                          [label]="ht.isRevoked ? 'Revoked' : ht.isEligible ? 'Eligible' : 'Withheld'"
                          [tone]="!ht.isRevoked && ht.isEligible ? 'success' : 'danger'"
                        />
                      </div>
                      <div class="font-semibold text-sm">{{ ht.examCycleName }}</div>
                      <div class="text-[var(--text-muted)]">
                        Attendance: {{ ht.attendancePercentageAtIssue }}% · Issued: {{ ht.issuedAtUtc | date: 'mediumDate' }}
                        @if (ht.rollNumber) {
                          <span> · Roll: <strong class="font-mono">{{ ht.rollNumber }}</strong></span>
                        }
                      </div>
                      @for (seat of ht.seatAssignments; track seat.id) {
                        <div class="text-[var(--text-secondary)]">• {{ seat.subjectName }} — {{ seat.roomLabel }} · Seat <strong>{{ seat.seatNumber }}</strong></div>
                      }
                      <div class="pt-1 flex justify-end">
                        <p-button label="Print Hall Ticket" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" [disabled]="!!ht.isRevoked" (onClick)="officialDocs.openHallTicket(ht)" />
                      </div>
                    </div>
                  }
                </div>
              </div>
            }

            <div class="space-y-4">
              @for (card of tr.gradeCards; track card.header.id) {
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 space-y-4 shadow-xs">
                  <div class="flex flex-wrap items-start justify-between gap-3 border-b border-[var(--border-subtle)] pb-4">
                    <div>
                      <div class="text-xs uppercase tracking-wider text-[var(--text-muted)]">{{ card.collegeName }}</div>
                      <h3 class="text-lg font-bold text-[var(--text-primary)] m-0">{{ card.header.examCycleName }} — Official Grade Card</h3>
                      <div class="text-xs text-[var(--text-secondary)] mt-1">
                        {{ tr.fullName }} ({{ tr.studentIdNumber }}) · {{ card.header.semesterName }} · Card #{{ card.header.gradeCardNumber }} (v{{ card.header.resultVersionNumber }})
                      </div>
                    </div>
                    <div class="text-right space-y-1.5">
                      <div><app-status-badge [label]="card.header.overallOutcome" [tone]="card.header.overallOutcome === 'Pass' ? 'success' : 'danger'" /></div>
                      <div class="text-xs font-mono font-semibold">SGPA {{ card.header.semesterGpa }} · CGPA {{ card.header.cumulativeGpa }}</div>
                      <p-button label="Print Grade Card" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openGradeCard(card, tr)" />
                    </div>
                  </div>

                  <div class="overflow-x-auto">
                    <table class="w-full text-xs text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-[11px] uppercase text-[var(--text-muted)]">
                          <th class="py-2 pr-3">Subject</th>
                          <th class="py-2 px-3">Credits</th>
                          <th class="py-2 px-3">Marks</th>
                          <th class="py-2 px-3">Grade</th>
                          <th class="py-2 px-3">Points</th>
                          <th class="py-2 pl-3">Action</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (sub of card.subjects; track sub.markId) {
                          <tr class="border-b border-[var(--border-subtle)]/50">
                            <td class="py-2.5 pr-3 font-semibold text-[var(--text-primary)]">{{ sub.subjectCode }} · {{ sub.subjectName }}</td>
                            <td class="py-2.5 px-3 font-mono">{{ sub.credits }}</td>
                            <td class="py-2.5 px-3 font-mono">{{ sub.totalMarks }} / {{ sub.maxMarks }} ({{ sub.percentage }}%)</td>
                            <td class="py-2.5 px-3 font-mono font-bold">{{ sub.letterGrade }}</td>
                            <td class="py-2.5 px-3 font-mono">{{ sub.gradePoints }}</td>
                            <td class="py-2.5 pl-3">
                              <p-button label="Request Revaluation" severity="secondary" [text]="true" size="small" (onClick)="openRevalModal(sub.markId)" />
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              }
            </div>
          }
        }
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="revalModalOpen" header="Request Paper Revaluation" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <textarea pTextarea rows="3" [(ngModel)]="revalReason" placeholder="Explain sections/questions to be re-evaluated *" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="revalModalOpen = false" />
            <p-button label="Submit Request" icon="pi pi-send" (onClick)="submitReval()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class GradeCardTranscriptPage implements OnInit {
  private readonly api = inject(ExamsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly transcript = signal<StudentTranscript | null>(null);
  protected readonly hallTickets = signal<ExamHallTicket[]>([]);

  protected revalModalOpen = false;
  private revalMarkId = '';
  protected revalReason = '';

  async ngOnInit(): Promise<void> {
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const cid = this.context.selectedCollegeId();

    try {
      const [tr, hts] = await Promise.all([
        firstValueFrom(this.api.getStudentTranscript(cid)),
        firstValueFrom(this.api.getMyHallTickets(cid))
      ]);
      this.transcript.set(tr);
      this.hallTickets.set(hts);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  openRevalModal(markId: string): void {
    this.revalMarkId = markId;
    this.revalReason = '';
    this.revalModalOpen = true;
  }

  async submitReval(): Promise<void> {
    if (!this.revalReason.trim()) return;
    try {
      await firstValueFrom(
        this.api.submitRevaluation({
          collegeId: this.context.selectedCollegeId(),
          studentExamMarkId: this.revalMarkId,
          reason: this.revalReason
        })
      );
      this.revalModalOpen = false;
      this.toast.success('Submitted', 'Revaluation request submitted to the Examination Board.');
    } catch (err) {
      this.toast.error('Submit Failed', parseApiError(err).detail);
    }
  }

  protected printPage(): void {
    const tr = this.transcript();
    if (tr && tr.studentId && tr.studentId !== '00000000-0000-0000-0000-000000000000') {
      this.officialDocs.openTranscript(tr);
      return;
    }
    if (typeof window !== 'undefined') {
      window.print();
    }
  }
}
