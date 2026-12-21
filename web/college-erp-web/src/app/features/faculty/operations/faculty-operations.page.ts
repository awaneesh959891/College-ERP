import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ProgressBarModule } from 'primeng/progressbar';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import {
  ExamDutyRole,
  FacultyAnnouncement,
  FacultyAttendanceRecord,
  FacultyAttendanceStatus,
  FacultyExamResponsibility,
  FacultyLeaveRequest,
  FacultyListItem,
  FacultySubstitution,
  FacultyWorkloadSummary
} from '@core/faculty/faculty.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-faculty-operations-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    ProgressBarModule,
    SelectModule,
    TabsModule,
    TextareaModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    StatusBadgeComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Faculty Operations"
        title="Workload, Attendance, Leaves, Substitutions & Reports"
        subtitle="Manage weekly teaching workload, daily faculty attendance, leave approvals, class substitutions, exam duties, and announcements."
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/faculty/directory" class="no-underline">
            <p-button label="Faculty Directory" icon="pi pi-users" severity="secondary" [outlined]="true" size="small" />
          </a>
          <p-button label="Export Workload Report" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportReport()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else {
        <section class="surface-card p-5">
          <p-tabs [(value)]="activeTab">
            <p-tablist>
              <p-tab value="workload">Workload Balance ({{ workload().length }})</p-tab>
              <p-tab value="leaves">Leave Approvals ({{ leaves().length }})</p-tab>
              <p-tab value="substitutions">Substitutions ({{ substitutions().length }})</p-tab>
              <p-tab value="attendance">Daily Attendance ({{ attendance().length }})</p-tab>
              <p-tab value="exams">Exam Duties ({{ exams().length }})</p-tab>
              <p-tab value="announcements">Announcements ({{ announcements().length }})</p-tab>
            </p-tablist>

            <p-tabpanels>
              <p-tabpanel value="workload">
                <div class="space-y-3 pt-4">
                  @if (workload().length === 0) {
                    <app-empty-state title="No faculty workload records" description="Onboard faculty and allocate subjects to monitor utilization." icon="pi pi-clock" />
                  } @else {
                    @for (w of workload(); track w.facultyMemberId) {
                      <div class="surface-card p-4 space-y-2">
                        <div class="flex flex-wrap items-center justify-between gap-2">
                          <div>
                            <a [routerLink]="['/faculty/profile', w.facultyMemberId]" class="font-semibold text-sm text-[var(--text-brand)] no-underline hover:underline">{{ w.fullName }}</a>
                            <span class="text-xs text-[var(--text-muted)] ml-2">{{ w.employeeCode }} · {{ w.departmentName || 'Unassigned' }} · {{ w.designation }}</span>
                          </div>
                          <div class="flex items-center gap-2 text-xs">
                            <span class="font-mono font-semibold">{{ w.allocatedWeeklyHours }} / {{ w.maxWeeklyHours }} hrs ({{ w.utilizationPercentage }}%)</span>
                            <app-status-badge [label]="w.isOverloaded ? 'Overloaded' : 'Balanced'" [tone]="w.isOverloaded ? 'danger' : 'success'" />
                          </div>
                        </div>
                        <p-progressbar [value]="w.utilizationPercentage > 100 ? 100 : w.utilizationPercentage" [showValue]="false" styleClass="h-2" />
                      </div>
                    }
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="leaves">
                <div class="space-y-3 pt-4">
                  @if (leaves().length === 0) {
                    <app-empty-state title="No leave requests" description="Faculty leave requests will appear here for approval." icon="pi pi-calendar-minus" />
                  } @else {
                    @for (lv of leaves(); track lv.id) {
                      <div class="surface-card p-4 flex flex-col lg:flex-row lg:items-center justify-between gap-4">
                        <div class="space-y-1">
                          <div class="flex flex-wrap items-center gap-2">
                            <span class="font-mono text-xs text-[var(--text-brand)]">{{ lv.requestNumber }}</span>
                            <span class="font-semibold text-sm">{{ lv.facultyName }}</span>
                            <app-status-badge [label]="lv.leaveType" tone="info" [dot]="false" />
                            <app-status-badge [label]="lv.status" [tone]="leaveTone(lv.status)" />
                          </div>
                          <div class="text-xs text-[var(--text-secondary)]">{{ lv.startDate }} to {{ lv.endDate }} ({{ lv.totalDays }} days) · {{ lv.reason }}</div>
                        </div>
                        @if (lv.status === 'Pending') {
                          <div class="flex items-center gap-2 shrink-0">
                            <p-button label="Approve" icon="pi pi-check" severity="success" size="small" (onClick)="reviewLeave(lv.id, true)" />
                            <p-button label="Reject" icon="pi pi-times" severity="danger" [outlined]="true" size="small" (onClick)="reviewLeave(lv.id, false)" />
                          </div>
                        }
                      </div>
                    }
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="substitutions">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    <p-button label="Assign Substitution" icon="pi pi-plus" size="small" (onClick)="subModalOpen = true" />
                  </div>
                  @if (substitutions().length === 0) {
                    <app-empty-state title="No class substitutions" description="Assign cover faculty whenever an instructor is on leave." icon="pi pi-arrows-h" />
                  } @else {
                    @for (sub of substitutions(); track sub.id) {
                      <div class="surface-card p-4 flex items-center justify-between gap-3">
                        <div class="space-y-1 text-xs">
                          <div class="font-semibold text-sm">{{ sub.subjectName }} ({{ sub.substitutionDate }} · {{ sub.startTime }} - {{ sub.endTime }})</div>
                          <div class="text-[var(--text-secondary)]">Cover: <strong>{{ sub.substituteFacultyName }}</strong> replacing <strong>{{ sub.originalFacultyName }}</strong> · {{ sub.reason }}</div>
                        </div>
                        <app-status-badge [label]="sub.status" [tone]="sub.status === 'Accepted' || sub.status === 'Completed' ? 'success' : sub.status === 'Declined' ? 'danger' : 'warning'" />
                      </div>
                    }
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="attendance">
                <div class="space-y-4 pt-4">
                  <div class="surface-card p-4 grid grid-cols-1 sm:grid-cols-5 gap-2 items-end">
                    <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="attForm.facultyMemberId" placeholder="Faculty Member" styleClass="w-full text-xs" />
                    <input type="date" pInputText [(ngModel)]="attForm.attendanceDate" class="text-xs" />
                    <p-select [options]="attendanceStatuses" [(ngModel)]="attForm.status" styleClass="w-full text-xs" />
                    <input type="number" pInputText [(ngModel)]="attForm.hoursWorked" placeholder="Hours" class="text-xs" />
                    <p-button label="Mark Attendance" icon="pi pi-check" size="small" [disabled]="!attForm.facultyMemberId" (onClick)="markAttendance()" />
                  </div>
                  @for (att of attendance(); track att.id) {
                    <div class="surface-card p-3 flex items-center justify-between text-xs">
                      <div>
                        <span class="font-semibold">{{ att.facultyName }}</span> ({{ att.employeeCode }}) · {{ att.attendanceDate }} · {{ att.hoursWorked }} hrs
                      </div>
                      <app-status-badge [label]="att.status" [tone]="att.status === 'Present' || att.status === 'OnDuty' ? 'success' : att.status === 'Absent' ? 'danger' : 'warning'" />
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="exams">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    <p-button label="Assign Exam Duty" icon="pi pi-plus" size="small" (onClick)="examModalOpen = true" />
                  </div>
                  @for (ex of exams(); track ex.id) {
                    <div class="surface-card p-3.5 flex items-center justify-between text-xs">
                      <div>
                        <div class="font-semibold text-sm">{{ ex.examName }} — {{ ex.subjectName }}</div>
                        <div class="text-[var(--text-secondary)]">{{ ex.facultyName }} · {{ ex.dutyRole }} · {{ ex.examDate }} {{ ex.startTime }}-{{ ex.endTime }} · {{ ex.hallOrRoom || 'Room TBA' }}</div>
                      </div>
                      <app-status-badge [label]="ex.isCompleted ? 'Completed' : 'Scheduled'" [tone]="ex.isCompleted ? 'success' : 'info'" />
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="announcements">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Publish Faculty Announcement</h3>
                    <input pInputText [(ngModel)]="annForm.title" placeholder="Announcement Title *" class="w-full text-xs" />
                    <div class="grid grid-cols-2 gap-2">
                      <p-select [options]="['General', 'Academic', 'Examination', 'HR']" [(ngModel)]="annForm.category" styleClass="w-full text-xs" />
                      <p-select [options]="['Normal', 'High', 'Urgent']" [(ngModel)]="annForm.priority" styleClass="w-full text-xs" />
                    </div>
                    <textarea pTextarea rows="3" [(ngModel)]="annForm.messageBody" placeholder="Message *" class="w-full text-xs"></textarea>
                    <p-button label="Publish" icon="pi pi-send" size="small" [disabled]="!annForm.title || !annForm.messageBody" (onClick)="publishAnnouncement()" />
                  </div>

                  <div class="lg:col-span-2 space-y-3">
                    @for (a of announcements(); track a.id) {
                      <div class="surface-card p-4 space-y-1">
                        <div class="flex items-center justify-between">
                          <span class="font-semibold text-sm">{{ a.title }}</span>
                          <app-status-badge [label]="a.priority" [tone]="a.priority === 'Urgent' ? 'danger' : 'info'" [dot]="false" />
                        </div>
                        <p class="text-xs text-[var(--text-secondary)] m-0">{{ a.messageBody }}</p>
                        <div class="text-[11px] text-[var(--text-muted)]">{{ a.category }} · {{ a.publishedBy }} · {{ a.publishedAtUtc | date: 'mediumDate' }}</div>
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        </section>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="subModalOpen" header="Assign Class Substitution" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="subForm.originalFacultyId" placeholder="Absent / Original Faculty *" styleClass="w-full" />
          <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="subForm.substituteFacultyId" placeholder="Substitute Faculty *" styleClass="w-full" />
          <input pInputText [(ngModel)]="subForm.subjectName" placeholder="Subject Name *" class="w-full" />
          <input type="date" pInputText [(ngModel)]="subForm.substitutionDate" class="w-full" />
          <div class="grid grid-cols-2 gap-2">
            <input type="time" pInputText [(ngModel)]="subForm.startTime" class="w-full" />
            <input type="time" pInputText [(ngModel)]="subForm.endTime" class="w-full" />
          </div>
          <input pInputText [(ngModel)]="subForm.reason" placeholder="Reason *" class="w-full" />
          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="subModalOpen = false" />
            <p-button label="Assign Cover" icon="pi pi-check" (onClick)="createSubstitution()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="examModalOpen" header="Assign Exam Responsibility" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="examForm.facultyMemberId" placeholder="Faculty Member *" styleClass="w-full" />
          <input pInputText [(ngModel)]="examForm.examName" placeholder="Exam Name (e.g. Fall End-Sem) *" class="w-full" />
          <input pInputText [(ngModel)]="examForm.subjectName" placeholder="Subject Name *" class="w-full" />
          <p-select [options]="dutyRoles" [(ngModel)]="examForm.dutyRole" styleClass="w-full" />
          <input type="date" pInputText [(ngModel)]="examForm.examDate" class="w-full" />
          <div class="grid grid-cols-2 gap-2">
            <input type="time" pInputText [(ngModel)]="examForm.startTime" class="w-full" />
            <input type="time" pInputText [(ngModel)]="examForm.endTime" class="w-full" />
          </div>
          <input pInputText [(ngModel)]="examForm.hallOrRoom" placeholder="Hall / Room" class="w-full" />
          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="examModalOpen = false" />
            <p-button label="Assign Duty" icon="pi pi-check" (onClick)="createExamDuty()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class FacultyOperationsPage implements OnInit {
  private readonly facultyApi = inject(FacultyApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected activeTab = 'workload';
  protected readonly error = signal<ApiError | null>(null);
  protected readonly workload = signal<FacultyWorkloadSummary[]>([]);
  protected readonly leaves = signal<FacultyLeaveRequest[]>([]);
  protected readonly substitutions = signal<FacultySubstitution[]>([]);
  protected readonly attendance = signal<FacultyAttendanceRecord[]>([]);
  protected readonly exams = signal<FacultyExamResponsibility[]>([]);
  protected readonly announcements = signal<FacultyAnnouncement[]>([]);
  protected readonly facultyList = signal<FacultyListItem[]>([]);

  protected subModalOpen = false;
  protected examModalOpen = false;

  protected readonly attendanceStatuses: FacultyAttendanceStatus[] = ['Present', 'Absent', 'Late', 'HalfDay', 'OnLeave', 'OnDuty'];
  protected readonly dutyRoles: ExamDutyRole[] = ['Invigilator', 'ChiefSuperintendent', 'PaperSetter', 'Evaluator', 'ExternalExaminer', 'PracticalExaminer'];

  protected attForm: { facultyMemberId: string; attendanceDate: string; status: FacultyAttendanceStatus; hoursWorked: number } = {
    facultyMemberId: '',
    attendanceDate: new Date().toISOString().slice(0, 10),
    status: 'Present',
    hoursWorked: 8
  };

  protected subForm = {
    originalFacultyId: '',
    substituteFacultyId: '',
    subjectName: '',
    substitutionDate: new Date().toISOString().slice(0, 10),
    startTime: '09:00',
    endTime: '10:00',
    reason: 'Leave coverage'
  };

  protected examForm: {
    facultyMemberId: string;
    examName: string;
    subjectName: string;
    dutyRole: ExamDutyRole;
    examDate: string;
    startTime: string;
    endTime: string;
    hallOrRoom: string;
  } = {
    facultyMemberId: '',
    examName: 'End-Semester Exam',
    subjectName: '',
    dutyRole: 'Invigilator',
    examDate: new Date().toISOString().slice(0, 10),
    startTime: '10:00',
    endTime: '13:00',
    hallOrRoom: 'Hall 1'
  };

  protected annForm = { title: '', category: 'General', priority: 'Normal', messageBody: '' };

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const [wl, lv, subs, att, ex, ann, fl] = await Promise.all([
        firstValueFrom(this.facultyApi.getWorkloadSummary(collegeId)),
        firstValueFrom(this.facultyApi.getLeaveRequests({ collegeId, pageSize: 50 })),
        firstValueFrom(this.facultyApi.getSubstitutions(collegeId)),
        firstValueFrom(this.facultyApi.getAttendance({ collegeId, pageSize: 50 })),
        firstValueFrom(this.facultyApi.getExamResponsibilities(collegeId)),
        firstValueFrom(this.facultyApi.getAnnouncements(collegeId)),
        firstValueFrom(this.facultyApi.getFaculty({ collegeId, pageSize: 100 }))
      ]);

      this.workload.set(wl);
      this.leaves.set(lv.items);
      this.substitutions.set(subs);
      this.attendance.set(att.items);
      this.exams.set(ex);
      this.announcements.set(ann);
      this.facultyList.set(fl.items);
      if (fl.items.length > 0 && !this.attForm.facultyMemberId) {
        this.attForm.facultyMemberId = fl.items[0].id;
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    }
  }

  async reviewLeave(id: string, approve: boolean): Promise<void> {
    await firstValueFrom(
      this.facultyApi.reviewLeaveRequest(id, {
        collegeId: this.context.selectedCollegeId(),
        approve,
        comments: approve ? 'Approved by HOD/Admin' : 'Declined due to schedule coverage'
      })
    );
    this.toast.success(approve ? 'Leave approved' : 'Leave rejected', 'Request status updated.');
    await this.loadAll();
  }

  async createSubstitution(): Promise<void> {
    try {
      await firstValueFrom(
        this.facultyApi.createSubstitution({
          collegeId: this.context.selectedCollegeId(),
          originalFacultyId: this.subForm.originalFacultyId,
          substituteFacultyId: this.subForm.substituteFacultyId,
          subjectName: this.subForm.subjectName,
          substitutionDate: this.subForm.substitutionDate,
          startTime: `${this.subForm.startTime}:00`,
          endTime: `${this.subForm.endTime}:00`,
          reason: this.subForm.reason
        })
      );
      this.subModalOpen = false;
      this.toast.success('Substitution assigned', this.subForm.subjectName);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Substitution failed', parseApiError(err).detail);
    }
  }

  async markAttendance(): Promise<void> {
    await firstValueFrom(
      this.facultyApi.upsertAttendance({
        collegeId: this.context.selectedCollegeId(),
        facultyMemberId: this.attForm.facultyMemberId,
        attendanceDate: this.attForm.attendanceDate,
        status: this.attForm.status,
        hoursWorked: Number(this.attForm.hoursWorked)
      })
    );
    this.toast.success('Attendance recorded', this.attForm.attendanceDate);
    await this.loadAll();
  }

  async createExamDuty(): Promise<void> {
    await firstValueFrom(
      this.facultyApi.createExamResponsibility(this.examForm.facultyMemberId, {
        collegeId: this.context.selectedCollegeId(),
        examName: this.examForm.examName,
        subjectName: this.examForm.subjectName,
        dutyRole: this.examForm.dutyRole,
        examDate: this.examForm.examDate,
        startTime: `${this.examForm.startTime}:00`,
        endTime: `${this.examForm.endTime}:00`,
        hallOrRoom: this.examForm.hallOrRoom || null
      })
    );
    this.examModalOpen = false;
    this.toast.success('Exam duty assigned', this.examForm.subjectName);
    await this.loadAll();
  }

  async publishAnnouncement(): Promise<void> {
    await firstValueFrom(
      this.facultyApi.createAnnouncement({
        collegeId: this.context.selectedCollegeId(),
        title: this.annForm.title,
        messageBody: this.annForm.messageBody,
        category: this.annForm.category,
        priority: this.annForm.priority,
        isPinned: false
      })
    );
    this.annForm = { title: '', category: 'General', priority: 'Normal', messageBody: '' };
    this.toast.success('Announcement published', 'Delivered to faculty portal feeds.');
    await this.loadAll();
  }

  async exportReport(): Promise<void> {
    const blob = await firstValueFrom(this.facultyApi.exportReport(this.context.selectedCollegeId()));
    this.adminApi.downloadBlob(blob, 'faculty-workload-report.xlsx');
  }

  leaveTone(status: string): BadgeTone {
    switch (status) {
      case 'Approved': return 'success';
      case 'Pending': return 'warning';
      case 'Rejected': return 'danger';
      default: return 'neutral';
    }
  }
}
