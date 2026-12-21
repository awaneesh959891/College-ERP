import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { TabsModule } from 'primeng/tabs';
import { DrawerModule } from 'primeng/drawer';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { Course } from '@core/admin/admin.models';
import { AdmissionsApiService } from '@core/admissions/admissions-api.service';
import {
  AdmissionApplicationListItem,
  AdmissionCycle,
  CounselingAppointment,
  CounselingSession,
  CounselingSessionStatus,
  EntranceExam,
  EntranceExamScore,
  EntranceExamStatus,
  MeritListEntry,
  SeatAllocation
} from '@core/admissions/admissions.models';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { NotificationService } from '@core/services/notification.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { DataTableColumn, DataTableComponent } from '@shared/ui/data-table/data-table.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

type SelectionTab = 'exams' | 'merit' | 'counseling' | 'allocation';

@Component({
  selector: 'app-selection-counseling-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    TabsModule,
    DrawerModule,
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
        title="Entrance Exams, Merit Selection, Counseling & Seat Allocation"
        subtitle="Manage entrance examinations, calculate weighted merit rankings, schedule counseling slots, and run category-aware seat allocation with waitlist promotion."
      >
        <div page-actions class="flex items-center gap-2">
          <label for="sel-cycle" class="text-xs font-medium">Active Cycle:</label>
          <p-select
            inputId="sel-cycle"
            [options]="cycles()"
            optionLabel="title"
            optionValue="id"
            [(ngModel)]="selectedCycleId"
            (ngModelChange)="loadCycleData()"
            styleClass="w-56 text-xs"
          />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
          <p-tab value="exams">Entrance Exams & Scores</p-tab>
          <p-tab value="merit">Merit List</p-tab>
          <p-tab value="counseling">Counseling Scheduling</p-tab>
          <p-tab value="allocation">Seat Allocation & Waitlist</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- Entrance Exams -->
          <p-tabpanel value="exams">
            <div class="pt-4 space-y-6">
              <app-data-table
                title="Entrance Examinations"
                subtitle="Scheduled entrance tests linked to admission cycles"
                [columns]="examColumns"
                [rows]="asRecordRows(exams())"
                searchPlaceholder="Filter exams..."
              >
                <div table-actions>
                  @if (canManage()) {
                    <p-button label="New Entrance Exam" icon="pi pi-plus" size="small" (onClick)="examDrawerOpen.set(true)" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.title }}</td>
                  <td>{{ row.examDate }} {{ row.startTime }}</td>
                  <td>{{ row.venue }}</td>
                  <td>{{ row.passingMarks }} / {{ row.maxMarks }} ({{ row.weightagePercentage }}% wt)</td>
                  <td>{{ row.candidateScoreCount }}</td>
                  <td class="text-right">
                    <p-button label="Scores" icon="pi pi-list" [text]="true" size="small" (onClick)="openScores(row)" />
                  </td>
                </ng-template>
              </app-data-table>

              @if (selectedExam(); as exam) {
                <section class="surface-card p-5 space-y-4">
                  <div class="flex items-center justify-between flex-wrap gap-2">
                    <h3 class="text-base font-semibold m-0">Candidate Scores — {{ exam.title }}</h3>
                  </div>

                  @if (canReview()) {
                    <div class="grid grid-cols-1 sm:grid-cols-4 gap-3 items-end rounded-lg bg-[var(--surface-muted)] p-3">
                      <div class="space-y-1">
                        <label for="sc-app" class="block text-xs font-medium">Applicant</label>
                        <p-select
                          inputId="sc-app"
                          [options]="cycleApplicants()"
                          optionLabel="fullName"
                          optionValue="id"
                          [(ngModel)]="scoreForm.applicationId"
                          placeholder="Select applicant"
                          styleClass="w-full text-xs"
                        />
                      </div>
                      <div class="space-y-1">
                        <label for="sc-hall" class="block text-xs font-medium">Hall Ticket</label>
                        <input id="sc-hall" type="text" pInputText [(ngModel)]="scoreForm.hallTicketNumber" placeholder="HT-2026-001" class="w-full text-xs" />
                      </div>
                      <div class="space-y-1">
                        <label for="sc-marks" class="block text-xs font-medium">Marks (Max {{ exam.maxMarks }})</label>
                        <p-inputNumber inputId="sc-marks" [(ngModel)]="scoreForm.marksObtained" [min]="0" [max]="exam.maxMarks" styleClass="w-full text-xs" />
                      </div>
                      <p-button label="Record Score" icon="pi pi-save" size="small" [loading]="acting()" (onClick)="recordScore()" />
                    </div>
                  }

                  <div class="space-y-2">
                    @for (sc of examScores(); track sc.id) {
                      <div class="flex items-center justify-between border border-[var(--border-subtle)] rounded-lg px-3 py-2 text-xs">
                        <div>
                          <strong class="font-mono-code">{{ sc.hallTicketNumber }}</strong> · {{ sc.applicantName }} ({{ sc.applicationNumber }})
                        </div>
                        <div class="flex items-center gap-2">
                          <span>{{ sc.marksObtained }} ({{ sc.percentage }}%)</span>
                          <app-status-badge [label]="sc.isQualified ? 'Qualified' : 'Not Qualified'" [tone]="sc.isQualified ? 'success' : 'danger'" />
                        </div>
                      </div>
                    }
                  </div>
                </section>
              }
            </div>
          </p-tabpanel>

          <!-- Merit List -->
          <p-tabpanel value="merit">
            <div class="pt-4 space-y-4">
              <div class="surface-card p-4 flex flex-wrap items-end gap-4">
                <div class="space-y-1">
                  <label for="ml-qual" class="block text-xs font-medium">Qualification Weight (%)</label>
                  <p-inputNumber inputId="ml-qual" [(ngModel)]="meritForm.qualWeight" [min]="0" [max]="100" styleClass="w-32 text-xs" />
                </div>
                <div class="space-y-1">
                  <label for="ml-ent" class="block text-xs font-medium">Entrance Exam Weight (%)</label>
                  <p-inputNumber inputId="ml-ent" [(ngModel)]="meritForm.entranceWeight" [min]="0" [max]="100" styleClass="w-32 text-xs" />
                </div>
                @if (canReview()) {
                  <p-button label="Compute & Publish Merit List" icon="pi pi-sort-numeric-down" size="small" [loading]="acting()" (onClick)="generateMeritList()" />
                }
              </div>

              <app-data-table
                title="Published Merit List"
                subtitle="Weighted academic + entrance score rankings"
                [columns]="meritColumns"
                [rows]="asRecordRows(meritList())"
                searchPlaceholder="Search ranked applicants..."
              >
                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code font-bold">#{{ row.rank }}</td>
                  <td class="font-mono-code text-xs">{{ row.applicationNumber }}</td>
                  <td class="font-medium">{{ row.applicantName }}</td>
                  <td><app-status-badge [label]="row.category" tone="info" /></td>
                  <td>{{ row.courseName }}</td>
                  <td>{{ row.previousPercentage }}% / {{ row.entranceExamScore ?? 'N/A' }}</td>
                  <td class="font-semibold">{{ row.meritScore }}</td>
                  <td><app-status-badge [label]="row.currentStage" tone="neutral" /></td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Counseling -->
          <p-tabpanel value="counseling">
            <div class="pt-4 space-y-6">
              <app-data-table
                title="Counseling Sessions"
                subtitle="Applicant counseling slots, schedules, and attendance"
                [columns]="counselingColumns"
                [rows]="asRecordRows(sessions())"
                searchPlaceholder="Filter sessions..."
              >
                <div table-actions>
                  @if (canManage()) {
                    <p-button label="New Counseling Session" icon="pi pi-plus" size="small" (onClick)="sessionDrawerOpen.set(true)" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-medium">{{ row.title }}</td>
                  <td>{{ row.sessionDate }} ({{ row.startTime }} - {{ row.endTime }})</td>
                  <td>{{ row.counselorName }}</td>
                  <td>{{ row.bookedSlots }} / {{ row.maxSlots }}</td>
                  <td><app-status-badge [label]="row.status" [tone]="row.status === 'Open' ? 'success' : 'neutral'" /></td>
                  <td class="text-right">
                    <p-button label="Slots" icon="pi pi-calendar-plus" [text]="true" size="small" (onClick)="openSessionAppointments(row)" />
                  </td>
                </ng-template>
              </app-data-table>

              @if (selectedSession(); as sess) {
                <section class="surface-card p-5 space-y-4">
                  <h3 class="text-base font-semibold m-0">Appointments — {{ sess.title }}</h3>
                  @if (canReview()) {
                    <div class="flex flex-wrap items-end gap-3 bg-[var(--surface-muted)] rounded-lg p-3">
                      <div class="space-y-1 flex-1 min-w-52">
                        <label for="cs-app" class="block text-xs font-medium">Schedule Applicant</label>
                        <p-select
                          inputId="cs-app"
                          [options]="cycleApplicants()"
                          optionLabel="fullName"
                          optionValue="id"
                          [(ngModel)]="appointAppId"
                          placeholder="Select applicant"
                          styleClass="w-full text-xs"
                        />
                      </div>
                      <p-button label="Book Counseling Slot" icon="pi pi-check" size="small" [loading]="acting()" (onClick)="bookAppointment()" />
                    </div>
                  }
                  <div class="space-y-2">
                    @for (a of appointments(); track a.id) {
                      <div class="flex items-center justify-between border border-[var(--border-subtle)] rounded-lg px-3 py-2 text-xs">
                        <div>
                          <strong>Slot #{{ a.slotNumber }}</strong> · {{ a.applicantName }} ({{ a.applicationNumber }})
                        </div>
                        <div class="flex items-center gap-2">
                          <app-status-badge [label]="a.attended ? 'Attended' : 'Scheduled'" [tone]="a.attended ? 'success' : 'info'" />
                          @if (canReview() && !a.attended) {
                            <p-button label="Mark Attended" [text]="true" size="small" (onClick)="markAttended(a)" />
                          }
                        </div>
                      </div>
                    }
                  </div>
                </section>
              }
            </div>
          </p-tabpanel>

          <!-- Seat Allocation & Waitlist -->
          <p-tabpanel value="allocation">
            <div class="pt-4 space-y-4">
              <div class="surface-card p-4 flex flex-wrap items-center justify-between gap-3">
                <div>
                  <h2 class="text-base font-semibold m-0">Category-Aware Seat Allocation & Waitlist Engine</h2>
                  <p class="text-xs text-[var(--text-secondary)] m-0">
                    Allocates ranked eligible candidates into reserved category and general seats; assigns waitlisted positions when quota capacity is full.
                  </p>
                </div>
                @if (canReview()) {
                  <p-button label="Run Seat Allocation" icon="pi pi-play" size="small" [loading]="acting()" (onClick)="runSeatAllocation()" />
                }
              </div>

              <app-data-table
                title="Latest Allocation & Waitlist Results"
                subtitle="Allocated and waitlisted seats with one-click waitlist promotion"
                [columns]="allocationColumns"
                [rows]="asRecordRows(allocations())"
                searchPlaceholder="Filter allocations..."
              >
                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs">{{ row.applicationNumber }}</td>
                  <td class="font-medium">{{ row.applicantName }}</td>
                  <td>{{ row.courseName }}{{ row.branchName ? ' · ' + row.branchName : '' }}</td>
                  <td><app-status-badge [label]="row.allocatedCategory" tone="info" /></td>
                  <td>Rank #{{ row.meritRankSnapshot }}{{ row.waitlistPosition ? ' (WL #' + row.waitlistPosition + ')' : '' }}</td>
                  <td>
                    <app-status-badge
                      [label]="row.status"
                      [tone]="row.status === 'Allocated' || row.status === 'Confirmed' || row.status === 'Promoted' ? 'success' : row.status === 'Waitlisted' ? 'warning' : 'neutral'"
                    />
                  </td>
                  <td class="text-right">
                    @if (canReview() && row.status === 'Waitlisted') {
                      <p-button label="Promote" icon="pi pi-arrow-up" [text]="true" size="small" (onClick)="promoteWaitlisted(row)" />
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>

      <!-- Exam Drawer -->
      <p-drawer appendTo="body" [visible]="examDrawerOpen()" (visibleChange)="examDrawerOpen.set($event)" position="right" header="Create Entrance Exam" styleClass="w-full sm:w-[30rem]">
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="ex-code" class="block text-sm font-medium">Exam Code</label>
              <input id="ex-code" type="text" pInputText [(ngModel)]="examForm.code" placeholder="ENT2026" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="ex-course" class="block text-sm font-medium">Course (optional)</label>
              <p-select inputId="ex-course" [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="examForm.courseId" [showClear]="true" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="ex-title" class="block text-sm font-medium">Exam Title</label>
            <input id="ex-title" type="text" pInputText [(ngModel)]="examForm.title" class="w-full" />
          </div>
          <div class="grid grid-cols-3 gap-2">
            <div class="space-y-1.5">
              <label for="ex-date" class="block text-xs font-medium">Date</label>
              <input id="ex-date" type="date" pInputText [(ngModel)]="examForm.examDate" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="ex-time" class="block text-xs font-medium">Start</label>
              <input id="ex-time" type="time" pInputText [(ngModel)]="examForm.startTime" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="ex-dur" class="block text-xs font-medium">Duration (m)</label>
              <p-inputNumber inputId="ex-dur" [(ngModel)]="examForm.durationMinutes" [min]="15" [max]="480" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="ex-venue" class="block text-sm font-medium">Venue</label>
            <input id="ex-venue" type="text" pInputText [(ngModel)]="examForm.venue" class="w-full" />
          </div>
          <div class="grid grid-cols-3 gap-2">
            <div class="space-y-1.5">
              <label for="ex-max" class="block text-xs font-medium">Max Marks</label>
              <p-inputNumber inputId="ex-max" [(ngModel)]="examForm.maxMarks" [min]="1" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="ex-pass" class="block text-xs font-medium">Pass Marks</label>
              <p-inputNumber inputId="ex-pass" [(ngModel)]="examForm.passingMarks" [min]="0" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="ex-wt" class="block text-xs font-medium">Merit Wt %</label>
              <p-inputNumber inputId="ex-wt" [(ngModel)]="examForm.weightagePercentage" [min]="0" [max]="100" styleClass="w-full" />
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="examDrawerOpen.set(false)" />
            <p-button label="Create Exam" [loading]="acting()" (onClick)="createExam()" />
          </div>
        </div>
      </p-drawer>

      <!-- Counseling Session Drawer -->
      <p-drawer appendTo="body" [visible]="sessionDrawerOpen()" (visibleChange)="sessionDrawerOpen.set($event)" position="right" header="Create Counseling Session" styleClass="w-full sm:w-[30rem]">
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="cs-title" class="block text-sm font-medium">Session Title</label>
            <input id="cs-title" type="text" pInputText [(ngModel)]="sessionForm.title" class="w-full" />
          </div>
          <div class="grid grid-cols-3 gap-2">
            <div class="space-y-1.5">
              <label for="cs-date" class="block text-xs font-medium">Date</label>
              <input id="cs-date" type="date" pInputText [(ngModel)]="sessionForm.sessionDate" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cs-start" class="block text-xs font-medium">Start</label>
              <input id="cs-start" type="time" pInputText [(ngModel)]="sessionForm.startTime" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cs-end" class="block text-xs font-medium">End</label>
              <input id="cs-end" type="time" pInputText [(ngModel)]="sessionForm.endTime" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="cs-venue" class="block text-sm font-medium">Venue / Video Meeting Link</label>
            <input id="cs-venue" type="text" pInputText [(ngModel)]="sessionForm.venueOrMeetingLink" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="cs-counselor" class="block text-sm font-medium">Counselor Name</label>
              <input id="cs-counselor" type="text" pInputText [(ngModel)]="sessionForm.counselorName" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cs-slots" class="block text-sm font-medium">Max Slots</label>
              <p-inputNumber inputId="cs-slots" [(ngModel)]="sessionForm.maxSlots" [min]="1" [max]="500" styleClass="w-full" />
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="sessionDrawerOpen.set(false)" />
            <p-button label="Create Session" [loading]="acting()" (onClick)="createSession()" />
          </div>
        </div>
      </p-drawer>
    </div>
  `
})
export class SelectionCounselingPage implements OnInit {
  private readonly admissionsApi = inject(AdmissionsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);

  protected readonly activeTab = signal<SelectionTab>('exams');
  protected readonly acting = signal(false);

  protected readonly cycles = signal<AdmissionCycle[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected selectedCycleId = '';

  protected readonly cycleApplicants = signal<AdmissionApplicationListItem[]>([]);
  protected readonly exams = signal<EntranceExam[]>([]);
  protected readonly selectedExam = signal<EntranceExam | null>(null);
  protected readonly examScores = signal<EntranceExamScore[]>([]);
  protected readonly meritList = signal<MeritListEntry[]>([]);
  protected readonly sessions = signal<CounselingSession[]>([]);
  protected readonly selectedSession = signal<CounselingSession | null>(null);
  protected readonly appointments = signal<CounselingAppointment[]>([]);
  protected readonly allocations = signal<SeatAllocation[]>([]);

  protected readonly examDrawerOpen = signal(false);
  protected examForm = {
    courseId: null as string | null,
    code: '',
    title: '',
    examDate: '2026-06-15',
    startTime: '10:00',
    durationMinutes: 120,
    venue: 'Main Examination Hall',
    maxMarks: 100,
    passingMarks: 40,
    weightagePercentage: 40,
    status: 'Scheduled' as EntranceExamStatus,
    instructions: ''
  };

  protected scoreForm = {
    applicationId: '',
    hallTicketNumber: '',
    marksObtained: 75,
    isPresent: true
  };

  protected meritForm = { qualWeight: 60, entranceWeight: 40 };

  protected readonly sessionDrawerOpen = signal(false);
  protected sessionForm = {
    title: '',
    sessionDate: '2026-07-01',
    startTime: '09:30',
    endTime: '16:30',
    venueOrMeetingLink: 'Admissions Block Room 204',
    counselorName: 'Dr. Elena Rostova',
    maxSlots: 40,
    status: 'Open' as CounselingSessionStatus,
    notes: ''
  };
  protected appointAppId = '';

  protected readonly examColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code' },
    { field: 'title', header: 'Exam' },
    { field: 'examDate', header: 'Schedule' },
    { field: 'venue', header: 'Venue' },
    { field: 'maxMarks', header: 'Pass / Weightage' },
    { field: 'candidateScoreCount', header: 'Scored' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly meritColumns: DataTableColumn[] = [
    { field: 'rank', header: 'Rank' },
    { field: 'applicationNumber', header: 'App #' },
    { field: 'applicantName', header: 'Applicant' },
    { field: 'category', header: 'Category' },
    { field: 'courseName', header: 'Course' },
    { field: 'previousPercentage', header: 'Qual / Ent' },
    { field: 'meritScore', header: 'Merit Score' },
    { field: 'currentStage', header: 'Stage' }
  ];

  protected readonly counselingColumns: DataTableColumn[] = [
    { field: 'title', header: 'Session Title' },
    { field: 'sessionDate', header: 'Date & Window' },
    { field: 'counselorName', header: 'Counselor' },
    { field: 'bookedSlots', header: 'Slots Used' },
    { field: 'status', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly allocationColumns: DataTableColumn[] = [
    { field: 'applicationNumber', header: 'App #' },
    { field: 'applicantName', header: 'Applicant' },
    { field: 'courseName', header: 'Course / Branch' },
    { field: 'allocatedCategory', header: 'Category' },
    { field: 'meritRankSnapshot', header: 'Rank / Waitlist' },
    { field: 'status', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  protected canManage(): boolean {
    return this.auth.hasPermission('admissions.manage');
  }

  protected canReview(): boolean {
    return this.auth.hasPermission('admissions.review');
  }

  protected asRecordRows<T>(items: T[]): Record<string, unknown>[] {
    return items as unknown as Record<string, unknown>[];
  }

  protected onTabChange(val: string | number | undefined): void {
    if (val) this.activeTab.set(String(val) as SelectionTab);
  }

  async onCollegeChanged(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    try {
      const [cycleList, coursesRes] = await Promise.all([
        firstValueFrom(this.admissionsApi.getCycles(collegeId)),
        firstValueFrom(this.adminApi.getCourses({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.cycles.set(cycleList);
      this.courses.set(coursesRes.items);
      this.selectedCycleId = cycleList[0]?.id ?? '';
      if (this.selectedCycleId) {
        await this.loadCycleData();
      }
    } catch {
      this.cycles.set([]);
    }
  }

  async loadCycleData(): Promise<void> {
    if (!this.selectedCycleId) return;
    const collegeId = this.context.selectedCollegeId();
    try {
      const [examList, sessList, merit, appsRes] = await Promise.all([
        firstValueFrom(this.admissionsApi.getEntranceExams(collegeId, this.selectedCycleId)),
        firstValueFrom(this.admissionsApi.getCounselingSessions(collegeId, this.selectedCycleId)),
        firstValueFrom(this.admissionsApi.getMeritList(this.selectedCycleId, null, collegeId)),
        firstValueFrom(this.admissionsApi.getApplications({ pageNumber: 1, pageSize: 200, collegeId, admissionCycleId: this.selectedCycleId }))
      ]);
      this.exams.set(examList);
      this.sessions.set(sessList);
      this.meritList.set(merit);
      this.cycleApplicants.set(appsRes.items);
    } catch {
      // ignore empty state
    }
  }

  async createExam(): Promise<void> {
    if (!this.selectedCycleId) return;
    this.acting.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.createEntranceExam({
          ...this.examForm,
          collegeId: this.context.selectedCollegeId(),
          admissionCycleId: this.selectedCycleId
        })
      );
      this.notifications.success('Entrance exam created');
      this.examDrawerOpen.set(false);
      await this.loadCycleData();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async openScores(exam: EntranceExam): Promise<void> {
    this.selectedExam.set(exam);
    this.examScores.set(
      await firstValueFrom(this.admissionsApi.getExamScores(exam.id, this.context.selectedCollegeId()))
    );
  }

  async recordScore(): Promise<void> {
    const exam = this.selectedExam();
    if (!exam) return;
    this.acting.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.recordExamScore(exam.id, {
          ...this.scoreForm,
          collegeId: this.context.selectedCollegeId()
        })
      );
      this.notifications.success('Entrance exam score recorded');
      await this.openScores(exam);
      await this.loadCycleData();
    } catch (err) {
      this.notifications.error('Score save failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async generateMeritList(): Promise<void> {
    if (!this.selectedCycleId) return;
    this.acting.set(true);
    try {
      const list = await firstValueFrom(
        this.admissionsApi.generateMeritList({
          collegeId: this.context.selectedCollegeId(),
          admissionCycleId: this.selectedCycleId,
          qualificationWeightPercent: this.meritForm.qualWeight,
          entranceWeightPercent: this.meritForm.entranceWeight
        })
      );
      this.meritList.set(list);
      this.notifications.success('Merit list computed', `${list.length} candidate(s) ranked.`);
    } catch (err) {
      this.notifications.error('Generation failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async createSession(): Promise<void> {
    if (!this.selectedCycleId) return;
    this.acting.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.createCounselingSession({
          ...this.sessionForm,
          collegeId: this.context.selectedCollegeId(),
          admissionCycleId: this.selectedCycleId
        })
      );
      this.notifications.success('Counseling session created');
      this.sessionDrawerOpen.set(false);
      await this.loadCycleData();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async openSessionAppointments(session: CounselingSession): Promise<void> {
    this.selectedSession.set(session);
    this.appointments.set(
      await firstValueFrom(this.admissionsApi.getAppointments(session.id, this.context.selectedCollegeId()))
    );
  }

  async bookAppointment(): Promise<void> {
    const session = this.selectedSession();
    if (!session || !this.appointAppId) return;
    this.acting.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.scheduleAppointment(session.id, {
          collegeId: this.context.selectedCollegeId(),
          applicationId: this.appointAppId
        })
      );
      this.notifications.success('Counseling appointment scheduled');
      await this.openSessionAppointments(session);
      await this.loadCycleData();
    } catch (err) {
      this.notifications.error('Scheduling failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async markAttended(appt: CounselingAppointment): Promise<void> {
    const session = this.selectedSession();
    if (!session) return;
    await firstValueFrom(
      this.admissionsApi.markCounselingAttendance(appt.id, {
        collegeId: this.context.selectedCollegeId(),
        attended: true
      })
    );
    this.notifications.success('Attendance recorded');
    await this.openSessionAppointments(session);
  }

  async runSeatAllocation(): Promise<void> {
    if (!this.selectedCycleId) return;
    this.acting.set(true);
    try {
      const summary = await firstValueFrom(
        this.admissionsApi.runSeatAllocation({
          collegeId: this.context.selectedCollegeId(),
          admissionCycleId: this.selectedCycleId,
          offerExpiryDays: 7
        })
      );
      this.allocations.set(summary.allocations);
      this.notifications.success(
        'Seat allocation completed',
        `Allocated: ${summary.allocatedCount} · Waitlisted: ${summary.waitlistedCount}`
      );
    } catch (err) {
      this.notifications.error('Allocation failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }

  async promoteWaitlisted(row: SeatAllocation): Promise<void> {
    this.acting.set(true);
    try {
      const promoted = await firstValueFrom(
        this.admissionsApi.promoteWaitlisted(row.id, {
          collegeId: this.context.selectedCollegeId(),
          offerExpiryDays: 7
        })
      );
      this.allocations.update((list) => list.map((x) => (x.id === promoted.id ? promoted : x)));
      this.notifications.success('Candidate promoted from waitlist');
    } catch (err) {
      this.notifications.error('Promotion failed', parseApiError(err).detail);
    } finally {
      this.acting.set(false);
    }
  }
}
