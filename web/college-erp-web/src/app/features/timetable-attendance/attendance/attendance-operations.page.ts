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
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AcademicYear, Classroom, Course, Section, Semester, Subject } from '@core/admin/admin.models';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import { FacultyListItem } from '@core/faculty/faculty.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { StudentListItem } from '@core/students/students.models';
import { TimetableAttendanceApiService } from '@core/timetable-attendance/timetable-attendance-api.service';
import {
  AttendanceCorrection,
  AttendanceRuleConfig,
  AttendanceSessionDetail,
  AttendanceSessionListItem,
  BiometricDevice,
  BiometricProviderType,
  BiometricPunchLog,
  QrAttendanceSession,
  StudentSessionAttendanceStatus
} from '@core/timetable-attendance/timetable-attendance.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { QrCodeSvgComponent } from '@shared/ui/qr-code/qr-code-svg.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-attendance-operations-page',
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
    QrCodeSvgComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Attendance Registers, QR & Biometrics"
        title="Attendance Operations & Rules"
        subtitle="Mark manual or bulk sessions without duplicates, run live QR check-ins, ingest biometric device punches, approve corrections & configure rules."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Bulk Mark Class" icon="pi pi-users" severity="secondary" [outlined]="true" size="small" (onClick)="bulkModalOpen = true" />
          <p-button label="Manual Attendance" icon="pi pi-check-square" size="small" (onClick)="openManualModal()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && sessions().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        <p-tabs [(value)]="activeTab">
          <p-tablist>
            <p-tab value="sessions">Sessions & QR Attendance ({{ sessions().length }})</p-tab>
            <p-tab value="corrections">Correction Approvals ({{ corrections().length }})</p-tab>
            <p-tab value="biometrics">Biometric Devices ({{ devices().length }})</p-tab>
            <p-tab value="rules">Configurable Rules ({{ rules().length }})</p-tab>
          </p-tablist>

          <p-tabpanels>
            <p-tabpanel value="sessions">
              <div class="grid grid-cols-1 lg:grid-cols-3 gap-5 pt-2">
                <div class="lg:col-span-2 space-y-2.5">
                  @if (sessions().length === 0) {
                    <app-empty-state title="No attendance sessions recorded" description="Use Manual or Bulk Attendance above to record class attendance." icon="pi pi-calendar-times" />
                  } @else {
                    @for (sess of sessions(); track sess.id) {
                      <div
                        class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 transition-colors hover:border-[var(--border-strong)]"
                      >
                        <div class="space-y-1">
                          <div class="flex flex-wrap items-center gap-2">
                            <span class="text-sm font-semibold text-[var(--text-primary)]">{{ sess.subjectName }} ({{ sess.subjectCode }})</span>
                            <app-status-badge [label]="sess.captureMethod" tone="info" />
                            <app-status-badge [label]="sess.approvalStatus" [tone]="approvalTone(sess.approvalStatus)" />
                            @if (sess.isQrActive) {
                              <span class="inline-flex items-center gap-1 text-[11px] font-semibold text-emerald-600 dark:text-emerald-300 animate-pulse">
                                <span class="w-2 h-2 rounded-full bg-emerald-500"></span> QR Live
                              </span>
                            }
                          </div>
                          <div class="text-xs text-[var(--text-muted)]">
                            {{ sess.sessionDate }} {{ sess.startTime }}–{{ sess.endTime }} · {{ sess.facultyName }} · {{ sess.topicCovered }}
                          </div>
                          <div class="text-xs font-mono text-[var(--text-secondary)]">
                            Present {{ sess.presentCount }} · Late {{ sess.lateCount }} · Absent {{ sess.absentCount }} · Rate {{ sess.attendanceRatePercentage }}%
                          </div>
                        </div>

                        <div class="flex flex-wrap items-center gap-2">
                          <p-button label="Details" severity="secondary" [outlined]="true" size="small" (onClick)="inspectSession(sess.id)" />
                          <p-button label="QR Code" icon="pi pi-qrcode" severity="secondary" [outlined]="true" size="small" (onClick)="openQr(sess.id)" />
                          @if (sess.approvalStatus === 'PendingApproval') {
                            <p-button label="Approve" icon="pi pi-check" severity="success" size="small" (onClick)="reviewSession(sess.id, true)" />
                          }
                          <p-button label="Notify Absents" icon="pi pi-bell" severity="warn" [outlined]="true" size="small" (onClick)="notifySessionParents(sess.id)" />
                        </div>
                      </div>
                    }
                  }
                </div>

                <div class="space-y-4">
                  @if (activeQr(); as qr) {
                    <div class="rounded-2xl border border-emerald-500/35 bg-[var(--surface-card)] p-5 text-center space-y-3">
                      <div class="text-sm font-semibold text-[var(--text-primary)]">Live QR Attendance Window</div>
                      <div class="text-xs text-[var(--text-muted)]">{{ qr.subjectName }} · Expires {{ qr.expiresAtUtc | date: 'shortTime' }}</div>
                      <app-qr-code-svg
                        [value]="buildQrCheckInUrl(qr.qrCodeToken)"
                        [displayValue]="qr.qrCodeToken"
                        label="Scan to Check In"
                      />
                      <div class="text-[11px] text-[var(--text-muted)]">
                        Students can scan with their phone camera or enter <code class="font-mono font-semibold">{{ qr.qrCodeToken }}</code> in My Schedule &amp; QR.
                      </div>
                      <div>
                        <p-button label="Close QR Window" severity="secondary" size="small" (onClick)="closeQr(qr.sessionId)" />
                      </div>
                    </div>
                  }

                  @if (selectedSession(); as det) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                      <div class="flex items-center justify-between">
                        <span class="text-sm font-semibold text-[var(--text-primary)]">Session Register ({{ det.records.length }})</span>
                        <span class="text-xs text-[var(--text-muted)]">{{ det.session.sessionDate }}</span>
                      </div>
                      <div class="space-y-2 max-h-80 overflow-y-auto">
                        @for (rec of det.records; track rec.id) {
                          <div class="flex items-center justify-between gap-2 p-2.5 rounded-xl bg-[var(--surface-muted)]/40 text-xs">
                            <div>
                              <div class="font-semibold text-[var(--text-primary)]">{{ rec.studentName }}</div>
                              <div class="text-[var(--text-muted)]">{{ rec.studentIdNumber }} · {{ rec.captureMethod }}</div>
                            </div>
                            <app-status-badge [label]="rec.status" [tone]="markTone(rec.status)" />
                          </div>
                        }
                      </div>
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <p-tabpanel value="corrections">
              <div class="space-y-2.5 pt-2">
                @if (corrections().length === 0) {
                  <app-empty-state title="No attendance correction requests" description="Student or faculty correction requests appear here for review." icon="pi pi-inbox" />
                } @else {
                  @for (c of corrections(); track c.id) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
                      <div class="space-y-1">
                        <div class="flex items-center gap-2">
                          <span class="text-xs font-mono text-[var(--text-muted)]">{{ c.requestNumber }}</span>
                          <span class="text-sm font-semibold text-[var(--text-primary)]">{{ c.studentName }} ({{ c.studentIdNumber }})</span>
                          <app-status-badge [label]="c.currentStatus + ' → ' + c.requestedStatus" tone="info" />
                          <app-status-badge [label]="c.status" [tone]="c.status === 'Approved' ? 'success' : c.status === 'Rejected' ? 'danger' : 'warning'" />
                        </div>
                        <div class="text-xs text-[var(--text-secondary)]">{{ c.subjectName }} ({{ c.sessionDate }}) · Reason: {{ c.reason }}</div>
                      </div>
                      @if (c.status === 'Pending') {
                        <div class="flex items-center gap-2">
                          <p-button label="Approve" icon="pi pi-check" severity="success" size="small" (onClick)="reviewCorrection(c.id, true)" />
                          <p-button label="Reject" icon="pi pi-times" severity="danger" [outlined]="true" size="small" (onClick)="reviewCorrection(c.id, false)" />
                        </div>
                      }
                    </div>
                  }
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="biometrics">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-5 pt-2">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Registered Terminals</h3>
                    <p-button label="Register Device" icon="pi pi-plus" size="small" (onClick)="deviceModalOpen = true" />
                  </div>
                  @for (dev of devices(); track dev.id) {
                    <div class="p-3 rounded-xl border border-[var(--border-subtle)] flex items-center justify-between gap-3">
                      <div>
                        <div class="text-sm font-semibold text-[var(--text-primary)]">{{ dev.deviceCode }} · {{ dev.deviceName }}</div>
                        <div class="text-xs text-[var(--text-muted)]">{{ dev.providerType }} · {{ dev.locationLabel }} · {{ dev.totalPunchesProcessed }} punches</div>
                      </div>
                      <app-status-badge [label]="dev.status" [tone]="dev.status === 'Active' ? 'success' : 'warning'" />
                    </div>
                  }

                  <div class="pt-3 border-t border-[var(--border-subtle)] space-y-2.5">
                    <h4 class="text-xs font-semibold uppercase tracking-wide text-[var(--text-muted)] m-0">Ingest Biometric Punch Batch</h4>
                    <p-select [options]="devices()" optionLabel="deviceName" optionValue="id" [(ngModel)]="punchForm.deviceId" placeholder="Biometric Device *" styleClass="w-full" />
                    <div class="grid grid-cols-2 gap-2">
                      <input pInputText [(ngModel)]="punchForm.externalPunchId" placeholder="External Punch ID *" />
                      <input pInputText [(ngModel)]="punchForm.personIdentifier" placeholder="Student ID / Roll No *" />
                    </div>
                    <p-button label="Sync Punch Now" icon="pi pi-sync" size="small" (onClick)="submitPunch()" />
                  </div>
                </div>

                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Recent Biometric Sync Logs</h3>
                  <div class="space-y-2 max-h-96 overflow-y-auto">
                    @for (log of biometricLogs(); track log.id) {
                      <div class="p-3 rounded-xl border border-[var(--border-subtle)] text-xs flex items-center justify-between gap-2">
                        <div>
                          <div class="font-semibold text-[var(--text-primary)]">{{ log.personIdentifier }} · {{ log.deviceCode }}</div>
                          <div class="text-[var(--text-muted)]">{{ log.processingOutcome }} · {{ log.punchedAtUtc | date: 'short' }}</div>
                        </div>
                        <app-status-badge [label]="log.processed ? 'Matched' : 'Skipped'" [tone]="log.processed ? 'success' : 'warning'" />
                      </div>
                    }
                  </div>
                </div>
              </div>
            </p-tabpanel>

            <p-tabpanel value="rules">
              <div class="grid grid-cols-1 lg:grid-cols-3 gap-5 pt-2">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Configure Attendance Rule</h3>
                  <input pInputText [(ngModel)]="ruleForm.ruleName" placeholder="Policy Name *" class="w-full" />
                  <div class="grid grid-cols-2 gap-2">
                    <div>
                      <label for="rule-min" class="text-[11px] text-[var(--text-muted)]">Min Required %</label>
                      <input id="rule-min" type="number" pInputText [(ngModel)]="ruleForm.minimumAttendancePercentage" class="w-full" />
                    </div>
                    <div>
                      <label for="rule-warn" class="text-[11px] text-[var(--text-muted)]">Warning %</label>
                      <input id="rule-warn" type="number" pInputText [(ngModel)]="ruleForm.warningThresholdPercentage" class="w-full" />
                    </div>
                  </div>
                  <div class="grid grid-cols-2 gap-2">
                    <div>
                      <label for="rule-grace" class="text-[11px] text-[var(--text-muted)]">Late Grace (min)</label>
                      <input id="rule-grace" type="number" pInputText [(ngModel)]="ruleForm.lateGraceMinutes" class="w-full" />
                    </div>
                    <div>
                      <label for="rule-window" class="text-[11px] text-[var(--text-muted)]">Correction Window (days)</label>
                      <input id="rule-window" type="number" pInputText [(ngModel)]="ruleForm.correctionWindowDays" class="w-full" />
                    </div>
                  </div>
                  <div class="space-y-1.5 text-xs">
                    <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="ruleForm.requireSessionApproval" [binary]="true" inputId="r-app" /><label for="r-app">Require session approval</label></div>
                    <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="ruleForm.allowQrCheckIn" [binary]="true" inputId="r-qr" /><label for="r-qr">Allow QR student check-in</label></div>
                    <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="ruleForm.autoNotifyParentsOnAbsence" [binary]="true" inputId="r-p1" /><label for="r-p1">Auto-notify parents on absence</label></div>
                    <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="ruleForm.isDefault" [binary]="true" inputId="r-def" /><label for="r-def">Set as default college policy</label></div>
                  </div>
                  <p-button label="Save Attendance Rule" icon="pi pi-save" size="small" (onClick)="saveRule()" />
                </div>

                <div class="lg:col-span-2 space-y-3">
                  @for (rule of rules(); track rule.id) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
                      <div>
                        <div class="flex items-center gap-2">
                          <span class="text-sm font-semibold text-[var(--text-primary)]">{{ rule.ruleName }}</span>
                          @if (rule.isDefault) {
                            <app-status-badge label="Default Policy" tone="success" />
                          }
                        </div>
                        <div class="text-xs text-[var(--text-muted)]">
                          Min {{ rule.minimumAttendancePercentage }}% · Warn {{ rule.warningThresholdPercentage }}% · Late grace {{ rule.lateGraceMinutes }}m · Correction window {{ rule.correctionWindowDays }}d
                        </div>
                      </div>
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="manualModalOpen" header="Mark Manual Attendance Session" [modal]="true" [style]="{ width: '38rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.academicYearId" placeholder="Academic Year *" styleClass="w-full" />
            <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.semesterId" placeholder="Semester *" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.courseId" placeholder="Course *" styleClass="w-full" />
            <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.subjectId" placeholder="Subject *" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="manualForm.facultyMemberId" placeholder="Faculty *" styleClass="w-full" />
            <p-select [options]="sections()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.sectionId" placeholder="Section" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-3 gap-2">
            <input type="date" pInputText [(ngModel)]="manualForm.sessionDate" />
            <input type="time" pInputText [(ngModel)]="manualForm.startTime" />
            <input type="time" pInputText [(ngModel)]="manualForm.endTime" />
          </div>
          <input pInputText [(ngModel)]="manualForm.topicCovered" placeholder="Topic Covered *" class="w-full" />
          <div class="max-h-56 overflow-y-auto space-y-2 border border-[var(--border-subtle)] rounded-xl p-3">
            @for (st of students(); track st.id) {
              <div class="flex items-center justify-between gap-2 text-xs">
                <span>{{ st.studentIdNumber }} · {{ st.fullName }}</span>
                <p-select [options]="['Present', 'Absent', 'Late', 'Excused']" [(ngModel)]="manualMarks[st.id]" styleClass="w-28" />
              </div>
            }
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="manualModalOpen = false" />
            <p-button label="Save Session" icon="pi pi-check" (onClick)="saveManualSession()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="bulkModalOpen" header="Bulk Attendance Session" [modal]="true" [style]="{ width: '34rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.academicYearId" placeholder="Academic Year *" styleClass="w-full" />
            <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.semesterId" placeholder="Semester *" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.courseId" placeholder="Course *" styleClass="w-full" />
            <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="manualForm.subjectId" placeholder="Subject *" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="manualForm.facultyMemberId" placeholder="Faculty *" styleClass="w-full" />
            <p-select [options]="['Present', 'Absent', 'Late', 'Excused']" [(ngModel)]="bulkDefaultStatus" placeholder="Default Status" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-3 gap-2">
            <input type="date" pInputText [(ngModel)]="manualForm.sessionDate" />
            <input type="time" pInputText [(ngModel)]="manualForm.startTime" />
            <input type="time" pInputText [(ngModel)]="manualForm.endTime" />
          </div>
          <input pInputText [(ngModel)]="manualForm.topicCovered" placeholder="Topic Covered *" class="w-full" />
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="bulkModalOpen = false" />
            <p-button label="Submit Bulk Attendance" icon="pi pi-check" (onClick)="saveBulkSession()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="deviceModalOpen" header="Register Biometric Terminal" [modal]="true" [style]="{ width: '30rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="devForm.deviceCode" placeholder="Device Code (e.g. BIO-MAIN-01) *" class="w-full" />
          <input pInputText [(ngModel)]="devForm.deviceName" placeholder="Device Name *" class="w-full" />
          <p-select [options]="providerTypes" [(ngModel)]="devForm.providerType" styleClass="w-full" />
          <input pInputText [(ngModel)]="devForm.locationLabel" placeholder="Location (e.g. Academic Block A Entrance) *" class="w-full" />
          <p-select [options]="classrooms()" optionLabel="name" optionValue="id" [(ngModel)]="devForm.classroomId" placeholder="Linked Classroom (optional)" styleClass="w-full" />
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="deviceModalOpen = false" />
            <p-button label="Register" icon="pi pi-check" (onClick)="saveDevice()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class AttendanceOperationsPage implements OnInit {
  private readonly api = inject(TimetableAttendanceApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly facultyApi = inject(FacultyApiService);
  private readonly studentsApi = inject(StudentsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected activeTab = 'sessions';
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly sessions = signal<AttendanceSessionListItem[]>([]);
  protected readonly selectedSession = signal<AttendanceSessionDetail | null>(null);
  protected readonly activeQr = signal<QrAttendanceSession | null>(null);
  protected readonly corrections = signal<AttendanceCorrection[]>([]);
  protected readonly devices = signal<BiometricDevice[]>([]);
  protected readonly biometricLogs = signal<BiometricPunchLog[]>([]);
  protected readonly rules = signal<AttendanceRuleConfig[]>([]);

  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected readonly subjects = signal<Subject[]>([]);
  protected readonly sections = signal<Section[]>([]);
  protected readonly classrooms = signal<Classroom[]>([]);
  protected readonly facultyList = signal<FacultyListItem[]>([]);
  protected readonly students = signal<StudentListItem[]>([]);

  protected manualModalOpen = false;
  protected bulkModalOpen = false;
  protected deviceModalOpen = false;
  protected bulkDefaultStatus: StudentSessionAttendanceStatus = 'Present';
  protected manualMarks: Record<string, StudentSessionAttendanceStatus> = {};

  protected manualForm = {
    academicYearId: '',
    semesterId: '',
    courseId: '',
    subjectId: '',
    facultyMemberId: '',
    sectionId: null as string | null,
    sessionDate: new Date().toISOString().slice(0, 10),
    startTime: '09:00',
    endTime: '10:00',
    topicCovered: ''
  };

  protected readonly providerTypes: BiometricProviderType[] = ['ZKTeco', 'Hikvision', 'Suprema', 'GenericWebhook'];
  protected devForm = {
    deviceCode: '',
    deviceName: '',
    providerType: 'ZKTeco' as BiometricProviderType,
    locationLabel: '',
    classroomId: null as string | null
  };

  protected punchForm = {
    deviceId: '',
    externalPunchId: '',
    personIdentifier: ''
  };

  protected ruleForm = {
    ruleName: 'Standard Institutional Policy',
    minimumAttendancePercentage: 75,
    warningThresholdPercentage: 80,
    criticalThresholdPercentage: 65,
    lateGraceMinutes: 10,
    lateCountWeight: 1,
    lateToAbsentConversionCount: 0,
    requireSessionApproval: false,
    allowQrCheckIn: true,
    qrTokenExpiryMinutes: 10,
    autoNotifyParentsOnAbsence: true,
    autoNotifyParentsOnShortage: true,
    correctionWindowDays: 7,
    isDefault: true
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
      const [sess, corr, devs, logs, rls, ay, sem, crs, sub, sec, rooms, fac, stu] = await Promise.all([
        firstValueFrom(this.api.getSessions({ collegeId, pageSize: 50 })),
        firstValueFrom(this.api.getCorrections(collegeId)),
        firstValueFrom(this.api.getBiometricDevices(collegeId)),
        firstValueFrom(this.api.getBiometricLogs(collegeId)),
        firstValueFrom(this.api.getRules(collegeId)),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getCourses({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSubjects({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getSections({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getClassrooms({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.facultyApi.getFaculty({ collegeId, pageSize: 100 })),
        firstValueFrom(this.studentsApi.getStudents({ collegeId, pageSize: 100 }))
      ]);

      this.sessions.set(sess.items);
      this.corrections.set(corr);
      this.devices.set(devs);
      this.biometricLogs.set(logs);
      this.rules.set(rls);
      this.academicYears.set(ay.items);
      this.semesters.set(sem.items);
      this.courses.set(crs.items);
      this.subjects.set(sub.items);
      this.sections.set(sec.items);
      this.classrooms.set(rooms.items);
      this.facultyList.set(fac.items);
      this.students.set(stu.items);
      for (const st of stu.items) {
        if (!this.manualMarks[st.id]) this.manualMarks[st.id] = 'Present';
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  openManualModal(): void {
    this.manualModalOpen = true;
  }

  async saveManualSession(): Promise<void> {
    if (!this.manualForm.academicYearId || !this.manualForm.semesterId || !this.manualForm.courseId || !this.manualForm.subjectId || !this.manualForm.facultyMemberId || !this.manualForm.topicCovered) {
      this.toast.warn('Missing details', 'Academic year, semester, course, subject, faculty, and topic are required.');
      return;
    }
    try {
      const entries = this.students().map((s) => ({
        studentId: s.id,
        status: this.manualMarks[s.id] ?? 'Present'
      }));
      await firstValueFrom(
        this.api.createManualSession({
          collegeId: this.context.selectedCollegeId(),
          ...this.manualForm,
          entries
        })
      );
      this.manualModalOpen = false;
      this.toast.success('Recorded', 'Manual attendance session saved and student percentages updated.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Failed', parseApiError(err).detail);
    }
  }

  async saveBulkSession(): Promise<void> {
    if (!this.manualForm.academicYearId || !this.manualForm.semesterId || !this.manualForm.courseId || !this.manualForm.subjectId || !this.manualForm.facultyMemberId || !this.manualForm.topicCovered) {
      this.toast.warn('Missing details', 'Complete session fields first.');
      return;
    }
    try {
      await firstValueFrom(
        this.api.createBulkSession({
          collegeId: this.context.selectedCollegeId(),
          ...this.manualForm,
          defaultStatus: this.bulkDefaultStatus
        })
      );
      this.bulkModalOpen = false;
      this.toast.success('Bulk Marked', 'All enrolled students marked cleanly.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Bulk Mark Failed', parseApiError(err).detail);
    }
  }

  async inspectSession(sessionId: string): Promise<void> {
    const det = await firstValueFrom(this.api.getSessionDetail(sessionId, this.context.selectedCollegeId()));
    this.selectedSession.set(det);
  }

  async reviewSession(sessionId: string, approve: boolean): Promise<void> {
    await firstValueFrom(this.api.reviewSession(sessionId, { collegeId: this.context.selectedCollegeId(), approve }));
    this.toast.success(approve ? 'Session Approved' : 'Session Rejected', 'Attendance standing updated.');
    await this.loadAll();
  }

  protected buildQrCheckInUrl(token: string): string {
    const origin = typeof window !== 'undefined' ? window.location.origin : '';
    return `${origin}/timetable-attendance/my-schedule?qr=${encodeURIComponent(token)}`;
  }

  async openQr(sessionId: string): Promise<void> {
    try {
      const qr = await firstValueFrom(this.api.generateQrCode(sessionId, { collegeId: this.context.selectedCollegeId() }));
      this.activeQr.set(qr);
      this.toast.success('QR Window Active', `Share code ${qr.qrCodeToken} with students.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('QR Failed', parseApiError(err).detail);
    }
  }

  async closeQr(sessionId: string): Promise<void> {
    await firstValueFrom(this.api.closeQrCode(sessionId, this.context.selectedCollegeId()));
    this.activeQr.set(null);
    await this.loadAll();
  }

  async notifySessionParents(sessionId: string): Promise<void> {
    const res = await firstValueFrom(this.api.notifyParents(this.context.selectedCollegeId(), sessionId));
    this.toast.success('Parent Notifications', `${res.notificationsDispatched} guardian alert(s) dispatched.`);
  }

  async reviewCorrection(id: string, approve: boolean): Promise<void> {
    await firstValueFrom(this.api.reviewCorrection(id, { collegeId: this.context.selectedCollegeId(), approve }));
    this.toast.success(approve ? 'Correction Approved' : 'Correction Rejected', 'Student record recalculated.');
    await this.loadAll();
  }

  async saveDevice(): Promise<void> {
    if (!this.devForm.deviceCode || !this.devForm.deviceName || !this.devForm.locationLabel) return;
    try {
      await firstValueFrom(this.api.registerBiometricDevice({ collegeId: this.context.selectedCollegeId(), ...this.devForm }));
      this.deviceModalOpen = false;
      this.toast.success('Device Registered', `${this.devForm.deviceCode} ready for biometric punch sync.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Register Failed', parseApiError(err).detail);
    }
  }

  async submitPunch(): Promise<void> {
    if (!this.punchForm.deviceId || !this.punchForm.externalPunchId || !this.punchForm.personIdentifier) return;
    try {
      const res = await firstValueFrom(
        this.api.ingestBiometricPunches({
          collegeId: this.context.selectedCollegeId(),
          deviceId: this.punchForm.deviceId,
          punches: [
            {
              externalPunchId: this.punchForm.externalPunchId,
              personIdentifier: this.punchForm.personIdentifier,
              punchedAtUtc: new Date().toISOString(),
              direction: 'In'
            }
          ]
        })
      );
      this.toast.success('Biometric Sync Complete', `${res.newlyProcessedCount} marked, ${res.duplicateSkippedCount} duplicate skipped.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Biometric Sync Failed', parseApiError(err).detail);
    }
  }

  async saveRule(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertRule({ collegeId: this.context.selectedCollegeId(), ...this.ruleForm }));
      this.toast.success('Rule Saved', `${this.ruleForm.ruleName} updated.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Rule Save Failed', parseApiError(err).detail);
    }
  }

  protected approvalTone(status: string): BadgeTone {
    switch (status) {
      case 'Approved':
      case 'Locked':
        return 'success';
      case 'PendingApproval':
        return 'warning';
      default:
        return 'danger';
    }
  }

  protected markTone(status: StudentSessionAttendanceStatus): BadgeTone {
    switch (status) {
      case 'Present':
        return 'success';
      case 'Late':
        return 'warning';
      case 'Excused':
        return 'info';
      default:
        return 'danger';
    }
  }
}
