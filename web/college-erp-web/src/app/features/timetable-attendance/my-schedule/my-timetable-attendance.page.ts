import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ProgressBarModule } from 'primeng/progressbar';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { TimetableAttendanceApiService } from '@core/timetable-attendance/timetable-attendance-api.service';
import {
  ResolvedTimetableView,
  StudentPersonalAttendance,
  StudentSessionAttendanceStatus
} from '@core/timetable-attendance/timetable-attendance.models';
import { AttendanceCalendarComponent } from '@shared/ui/attendance-calendar/attendance-calendar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-my-timetable-attendance-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    ProgressBarModule,
    SelectModule,
    TextareaModule,
    PageHeaderComponent,
    MetricCardComponent,
    AttendanceCalendarComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Self-Service Schedule & Attendance"
        title="My Timetable & Attendance"
        subtitle="Check in with live QR codes, review your weekly timetable, track subject-wise attendance against institutional minimums & submit correction requests."
      >
        <div class="flex flex-wrap items-center gap-2">
          <input
            pInputText
            [(ngModel)]="qrTokenInput"
            (keyup.enter)="checkInQr()"
            placeholder="Paste QR Token or Scan Link (e.g. QR-...)"
            class="w-60"
            aria-label="QR Code Token"
          />
          <p-button label="QR Check-In" icon="pi pi-qrcode" size="small" [loading]="checkingIn()" (onClick)="checkInQr()" />
        </div>
      </app-page-header>

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !attendance()) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (attendance(); as att) {
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <app-metric-card
              label="My Overall Attendance"
              [value]="att.overallAttendancePercentage + '%'"
              [hint]="'Required minimum: ' + att.requiredMinimumPercentage + '%'"
              icon="pi pi-percentage"
            />
            <app-metric-card
              label="Subjects Tracked"
              [value]="'' + att.bySubject.length"
              [hint]="att.recentRecords.length + ' recent class marks'"
              icon="pi pi-book"
            />
            <app-metric-card
              label="Correction Requests"
              [value]="'' + att.correctionRequests.length"
              [hint]="att.shortageAlerts.length + ' shortage alert(s)'"
              icon="pi pi-file-edit"
            />
          </div>

          <div class="grid grid-cols-1 xl:grid-cols-2 gap-5">
            <app-attendance-calendar [days]="att.calendarDays" title="My Attendance Calendar" />

            <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
              <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Subject-Wise Attendance</h3>
              @if (att.bySubject.length === 0) {
                <app-empty-state title="No attendance marks yet" description="Marks appear once faculty take class sessions or QR check-ins." icon="pi pi-calendar" />
              } @else {
                @for (sub of att.bySubject; track sub.subjectId) {
                  <div class="space-y-1">
                    <div class="flex justify-between text-xs">
                      <span class="font-semibold text-[var(--text-primary)]">{{ sub.subjectCode }} · {{ sub.subjectName }}</span>
                      <span class="font-mono font-semibold">{{ sub.attendancePercentage }}%</span>
                    </div>
                    <p-progressbar [value]="sub.attendancePercentage" [showValue]="false" styleClass="h-2" />
                  </div>
                }
              }
            </div>
          </div>

          <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
            <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Recent Class Marks & Corrections</h3>
            <div class="space-y-2">
              @for (rec of att.recentRecords; track rec.id) {
                <div class="p-3 rounded-xl border border-[var(--border-subtle)] flex flex-wrap items-center justify-between gap-2 text-xs">
                  <div>
                    <div class="font-semibold text-[var(--text-primary)]">{{ rec.markedAtUtc | date: 'medium' }} · {{ rec.captureMethod }}</div>
                    <div class="text-[var(--text-muted)]">{{ rec.remarks || 'Recorded class mark' }}</div>
                  </div>
                  <div class="flex items-center gap-2">
                    <app-status-badge [label]="rec.status" [tone]="rec.status === 'Present' ? 'success' : rec.status === 'Late' ? 'warning' : 'danger'" />
                    @if (rec.status !== 'Present') {
                      <p-button label="Request Correction" severity="secondary" [outlined]="true" size="small" (onClick)="openCorrectionModal(rec.id)" />
                    }
                  </div>
                </div>
              }
            </div>
          </div>
        }

        @if (timetable(); as tt) {
          <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
            <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">My Published Weekly Timetable ({{ tt.entries.length }} classes)</h3>
            <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
              @for (slot of tt.entries; track slot.id) {
                <div class="p-3 rounded-xl border border-[var(--border-subtle)] space-y-1">
                  <div class="flex justify-between text-xs">
                    <span class="font-semibold text-[var(--text-brand)]">{{ slot.dayOfWeek }} · {{ slot.startTime }}–{{ slot.endTime }}</span>
                    <app-status-badge [label]="slot.slotKind" tone="info" />
                  </div>
                  <div class="text-sm font-semibold">{{ slot.subjectName }}</div>
                  <div class="text-xs text-[var(--text-muted)]">{{ slot.facultyName ?? 'Faculty' }} · {{ slot.roomLabel ?? slot.classroomName ?? 'Room TBD' }}</div>
                </div>
              }
            </div>
          </div>
        }
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="corrModalOpen" header="Submit Attendance Correction Request" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="['Present', 'Excused', 'Late']" [(ngModel)]="corrForm.requestedStatus" styleClass="w-full" />
          <textarea pTextarea rows="3" [(ngModel)]="corrForm.reason" placeholder="Reason for correction *" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="corrModalOpen = false" />
            <p-button label="Submit Request" icon="pi pi-send" (onClick)="submitCorrection()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class MyTimetableAttendancePage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(TimetableAttendanceApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected readonly loading = signal(false);
  protected readonly checkingIn = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly attendance = signal<StudentPersonalAttendance | null>(null);
  protected readonly timetable = signal<ResolvedTimetableView | null>(null);

  protected qrTokenInput = '';
  protected corrModalOpen = false;
  protected corrForm: { recordId: string; requestedStatus: StudentSessionAttendanceStatus; reason: string } = {
    recordId: '',
    requestedStatus: 'Present',
    reason: ''
  };

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    const qrParam = this.route.snapshot.queryParamMap.get('qr');
    if (qrParam) {
      this.qrTokenInput = qrParam;
      await this.checkInQr();
    } else {
      await this.loadAll();
    }
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const [att, tt] = await Promise.all([
        firstValueFrom(this.api.getMyAttendance(collegeId)),
        firstValueFrom(this.api.getStudentTimetableView(collegeId))
      ]);
      this.attendance.set(att);
      this.timetable.set(tt);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async checkInQr(): Promise<void> {
    const token = this.extractQrToken(this.qrTokenInput);
    if (!token) return;
    this.checkingIn.set(true);
    try {
      const res = await firstValueFrom(
        this.api.checkInWithQr({ collegeId: this.context.selectedCollegeId(), qrCodeToken: token })
      );
      this.qrTokenInput = '';
      this.toast.success('Checked In', res.message);
      await this.loadAll();
    } catch (err) {
      this.toast.error('QR Check-In Failed', parseApiError(err).detail);
    } finally {
      this.checkingIn.set(false);
    }
  }

  private extractQrToken(raw: string): string {
    const trimmed = raw.trim();
    if (!trimmed) return '';
    try {
      if (trimmed.includes('qr=')) {
        const parsed = new URL(trimmed, 'http://localhost');
        return parsed.searchParams.get('qr')?.trim() ?? trimmed;
      }
    } catch {
      // Fallback to raw token when input is not a valid URL
    }
    return trimmed;
  }

  openCorrectionModal(recordId: string): void {
    this.corrForm = { recordId, requestedStatus: 'Present', reason: '' };
    this.corrModalOpen = true;
  }

  async submitCorrection(): Promise<void> {
    if (!this.corrForm.reason.trim()) return;
    try {
      await firstValueFrom(
        this.api.submitCorrection({
          collegeId: this.context.selectedCollegeId(),
          attendanceRecordId: this.corrForm.recordId,
          requestedStatus: this.corrForm.requestedStatus,
          reason: this.corrForm.reason
        })
      );
      this.corrModalOpen = false;
      this.toast.success('Submitted', 'Correction request sent to faculty/admin for approval.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Request Failed', parseApiError(err).detail);
    }
  }
}
