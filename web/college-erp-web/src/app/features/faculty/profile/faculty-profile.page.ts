import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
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
import { AcademicYear, Branch, Course, Department, Section, Semester, Subject } from '@core/admin/admin.models';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import {
  FacultyClassAllocation,
  FacultyDetail,
  FacultyDocument,
  FacultyPerformanceRecord,
  FacultyStatus,
  FacultySubjectAllocation,
  FacultyTimetableSlot,
  PerformanceRecordType
} from '@core/faculty/faculty.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-faculty-profile-page',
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
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Faculty 360° Profile"
        [title]="faculty() ? faculty()!.fullName : 'Faculty Profile'"
        [subtitle]="faculty() ? faculty()!.employeeCode + ' · ' + faculty()!.designation + ' · ' + (faculty()!.primaryDepartmentName || 'Unassigned') : 'Loading faculty profile...'"
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/faculty/directory" class="no-underline">
            <p-button label="Back to Roster" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" size="small" />
          </a>
          @if (faculty() && !faculty()!.onboardingCompleted) {
            <p-button label="Complete Onboarding" icon="pi pi-check-circle" severity="success" size="small" (onClick)="completeOnboarding()" />
          }
          @if (faculty()) {
            <p-button label="Change Status" icon="pi pi-sliders-h" [outlined]="true" size="small" (onClick)="statusModalOpen = true" />
          }
        </div>
      </app-page-header>

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadProfile()" />
      } @else if (loading() && !faculty()) {
        <app-skeleton-loader preset="card" [rows]="4" />
      } @else if (faculty(); as f) {
        <section class="surface-card p-5 grid grid-cols-1 md:grid-cols-4 gap-4 items-center">
          <div class="md:col-span-2 flex items-center gap-4">
            <div class="w-14 h-14 rounded-2xl flex items-center justify-center text-white text-lg font-semibold shrink-0" style="background: var(--gradient-brand);">
              {{ f.firstName.charAt(0) }}{{ f.lastName.charAt(0) }}
            </div>
            <div class="min-w-0">
              <div class="flex flex-wrap items-center gap-2">
                <span class="font-mono text-xs font-semibold text-[var(--text-brand)]">{{ f.employeeCode }}</span>
                <app-status-badge [label]="f.status" [tone]="statusTone(f.status)" />
              </div>
              <div class="text-sm font-semibold truncate">{{ f.email }} · {{ f.phoneNumber }}</div>
              <div class="text-xs text-[var(--text-secondary)]">
                {{ f.employmentType }} · Joined {{ f.joiningDate }} @if (f.officeLocation) { · {{ f.officeLocation }} }
              </div>
            </div>
          </div>

          <div class="md:col-span-2 rounded-xl bg-[var(--surface-muted)] p-3 space-y-1.5">
            <div class="flex items-center justify-between text-xs">
              <span class="font-medium">Weekly Workload Allocation</span>
              <span class="font-semibold">{{ f.allocatedWeeklyHours }} / {{ f.maxWeeklyHours }} hrs</span>
            </div>
            <p-progressbar [value]="workloadPercent(f)" [showValue]="false" styleClass="h-2" />
          </div>
        </section>

        <section class="surface-card p-5">
          <p-tabs [(value)]="activeTab">
            <p-tablist>
              <p-tab value="profile">Profile & Departments</p-tab>
              <p-tab value="qualifications">Qualifications & History</p-tab>
              <p-tab value="allocations">Subjects, Classes & Timetable</p-tab>
              <p-tab value="documents">Documents ({{ f.documents.length }})</p-tab>
              <p-tab value="performance">Performance Records ({{ performanceRecords().length }})</p-tab>
            </p-tablist>

            <p-tabpanels>
              <p-tabpanel value="profile">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Personal & Contact Details</h3>
                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                      <div>
                        <label for="fp-fn" class="block text-xs font-medium mb-1">First Name</label>
                        <input id="fp-fn" pInputText [(ngModel)]="profileForm.firstName" class="w-full" />
                      </div>
                      <div>
                        <label for="fp-ln" class="block text-xs font-medium mb-1">Last Name</label>
                        <input id="fp-ln" pInputText [(ngModel)]="profileForm.lastName" class="w-full" />
                      </div>
                      <div>
                        <label for="fp-ph" class="block text-xs font-medium mb-1">Phone</label>
                        <input id="fp-ph" pInputText [(ngModel)]="profileForm.phoneNumber" class="w-full" />
                      </div>
                      <div>
                        <label for="fp-off" class="block text-xs font-medium mb-1">Office Location</label>
                        <input id="fp-off" pInputText [(ngModel)]="profileForm.officeLocation" class="w-full" />
                      </div>
                      <div class="sm:col-span-2">
                        <label for="fp-spec" class="block text-xs font-medium mb-1">Specialization</label>
                        <input id="fp-spec" pInputText [(ngModel)]="profileForm.specialization" class="w-full" />
                      </div>
                      <div class="sm:col-span-2">
                        <label for="fp-addr" class="block text-xs font-medium mb-1">Address</label>
                        <input id="fp-addr" pInputText [(ngModel)]="profileForm.addressLine1" class="w-full" />
                      </div>
                    </div>
                    <div class="flex justify-end">
                      <p-button label="Save Profile" icon="pi pi-check" size="small" [loading]="saving()" (onClick)="saveProfile()" />
                    </div>
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Department Assignments ({{ f.departmentAssignments.length }})</h3>
                    @for (da of f.departmentAssignments; track da.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ da.departmentName }} · {{ da.roleTitle }}</div>
                          <div class="text-[var(--text-secondary)]">From {{ da.effectiveFrom }} {{ da.isPrimary ? '· Primary' : '' }}</div>
                        </div>
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeDeptAssignment(da.id)" />
                      </div>
                    }
                    <div class="grid grid-cols-1 sm:grid-cols-3 gap-2 pt-2 border-t border-[var(--border-subtle)]">
                      <p-select [options]="departments()" optionLabel="name" optionValue="id" [(ngModel)]="deptForm.departmentId" placeholder="Department" styleClass="w-full text-xs" />
                      <input pInputText [(ngModel)]="deptForm.roleTitle" placeholder="Role (e.g. Coordinator)" class="text-xs" />
                      <p-button label="Assign" icon="pi pi-plus" size="small" [disabled]="!deptForm.departmentId" (onClick)="addDeptAssignment()" />
                    </div>
                  </div>
                </div>
              </p-tabpanel>

              <p-tabpanel value="qualifications">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Academic Qualifications ({{ f.qualifications.length }})</h3>
                    @for (q of f.qualifications; track q.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-start justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ q.degreeName }} in {{ q.fieldOfStudy }} ({{ q.completionYear }})</div>
                          <div class="text-[var(--text-secondary)]">{{ q.institution }} @if (q.gradeOrHonors) { · {{ q.gradeOrHonors }} }</div>
                        </div>
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeQualification(q.id)" />
                      </div>
                    }
                    <div class="space-y-2 pt-2 border-t border-[var(--border-subtle)]">
                      <div class="grid grid-cols-2 gap-2">
                        <input pInputText [(ngModel)]="qualForm.degreeName" placeholder="Degree (Ph.D., M.Tech) *" class="text-xs" />
                        <input pInputText [(ngModel)]="qualForm.fieldOfStudy" placeholder="Field of Study *" class="text-xs" />
                      </div>
                      <div class="grid grid-cols-2 gap-2">
                        <input pInputText [(ngModel)]="qualForm.institution" placeholder="University / Institution *" class="text-xs" />
                        <input type="number" pInputText [(ngModel)]="qualForm.completionYear" placeholder="Year" class="text-xs" />
                      </div>
                      <p-button label="Add Qualification" icon="pi pi-plus" size="small" [disabled]="!qualForm.degreeName || !qualForm.institution" (onClick)="addQualification()" />
                    </div>
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Employment History ({{ f.employmentHistories.length }})</h3>
                    @for (eh of f.employmentHistories; track eh.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-start justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ eh.roleTitle }} — {{ eh.organizationName }}</div>
                          <div class="text-[var(--text-secondary)]">{{ eh.startDate }} to {{ eh.isCurrent ? 'Present' : eh.endDate }}</div>
                        </div>
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeHistory(eh.id)" />
                      </div>
                    }
                    <div class="space-y-2 pt-2 border-t border-[var(--border-subtle)]">
                      <div class="grid grid-cols-2 gap-2">
                        <input pInputText [(ngModel)]="histForm.organizationName" placeholder="Organization *" class="text-xs" />
                        <input pInputText [(ngModel)]="histForm.roleTitle" placeholder="Role Title *" class="text-xs" />
                      </div>
                      <div class="grid grid-cols-2 gap-2">
                        <input type="date" pInputText [(ngModel)]="histForm.startDate" class="text-xs" />
                        <input type="date" pInputText [(ngModel)]="histForm.endDate" class="text-xs" />
                      </div>
                      <p-button label="Add Employment Record" icon="pi pi-plus" size="small" [disabled]="!histForm.organizationName || !histForm.roleTitle" (onClick)="addHistory()" />
                    </div>
                  </div>
                </div>
              </p-tabpanel>

              <p-tabpanel value="allocations">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Subject Allocations ({{ subjectAllocs().length }})</h3>
                    @for (sa of subjectAllocs(); track sa.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ sa.subjectCode }} · {{ sa.subjectName }}</div>
                          <div class="text-[var(--text-secondary)]">{{ sa.courseName }} · {{ sa.weeklyHours }} hrs/wk</div>
                        </div>
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeSubjectAlloc(sa.id)" />
                      </div>
                    }
                    <div class="space-y-2 pt-2 border-t border-[var(--border-subtle)]">
                      <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="subjAllocForm.academicYearId" placeholder="Academic Year" styleClass="w-full text-xs" />
                      <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="subjAllocForm.courseId" placeholder="Course" styleClass="w-full text-xs" />
                      <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="subjAllocForm.subjectId" [filter]="true" placeholder="Subject" styleClass="w-full text-xs" />
                      <p-select [options]="sections()" optionLabel="name" optionValue="id" [(ngModel)]="subjAllocForm.sectionId" [showClear]="true" placeholder="Section (optional)" styleClass="w-full text-xs" />
                      <input type="number" pInputText [(ngModel)]="subjAllocForm.weeklyHours" placeholder="Weekly Hours" class="w-full text-xs" />
                      <p-button label="Allocate Subject" icon="pi pi-plus" size="small" [disabled]="!subjAllocForm.academicYearId || !subjAllocForm.courseId || !subjAllocForm.subjectId" (onClick)="addSubjectAlloc()" />
                    </div>
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Class / Section Allocations ({{ classAllocs().length }})</h3>
                    @for (ca of classAllocs(); track ca.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ ca.sectionName }} · {{ ca.roleLabel }}</div>
                          <div class="text-[var(--text-secondary)]">{{ ca.academicYearName }}</div>
                        </div>
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeClassAlloc(ca.id)" />
                      </div>
                    }
                    <div class="space-y-2 pt-2 border-t border-[var(--border-subtle)]">
                      <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="classAllocForm.academicYearId" placeholder="Academic Year" styleClass="w-full text-xs" />
                      <p-select [options]="sections()" optionLabel="name" optionValue="id" [(ngModel)]="classAllocForm.sectionId" placeholder="Section" styleClass="w-full text-xs" />
                      <input pInputText [(ngModel)]="classAllocForm.roleLabel" placeholder="Role (Class Advisor / Mentor)" class="w-full text-xs" />
                      <p-button label="Allocate Class" icon="pi pi-plus" size="small" [disabled]="!classAllocForm.academicYearId || !classAllocForm.sectionId" (onClick)="addClassAlloc()" />
                    </div>
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Faculty Timetable ({{ timetableSlots().length }})</h3>
                    @for (ts of timetableSlots(); track ts.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ ts.dayOfWeek }} · {{ ts.startTime }} - {{ ts.endTime }}</div>
                          <div class="text-[var(--text-secondary)]">{{ ts.subjectName }} · {{ ts.roomLabel || 'Room TBA' }} ({{ ts.durationHours }}h)</div>
                        </div>
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeSlot(ts.id)" />
                      </div>
                    }
                    <div class="space-y-2 pt-2 border-t border-[var(--border-subtle)]">
                      <p-select [options]="dayOptions" optionLabel="label" optionValue="value" [(ngModel)]="slotForm.dayOfWeek" styleClass="w-full text-xs" />
                      <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="slotForm.courseId" placeholder="Course" styleClass="w-full text-xs" />
                      <input pInputText [(ngModel)]="slotForm.subjectName" placeholder="Subject Name *" class="w-full text-xs" />
                      <div class="grid grid-cols-2 gap-2">
                        <input type="time" pInputText [(ngModel)]="slotForm.startTime" class="text-xs" />
                        <input type="time" pInputText [(ngModel)]="slotForm.endTime" class="text-xs" />
                      </div>
                      <input pInputText [(ngModel)]="slotForm.roomLabel" placeholder="Room / Lab" class="w-full text-xs" />
                      <p-button label="Add Timetable Slot" icon="pi pi-plus" size="small" [disabled]="!slotForm.courseId || !slotForm.subjectName" (onClick)="addSlot()" />
                    </div>
                  </div>
                </div>
              </p-tabpanel>

              <p-tabpanel value="documents">
                <div class="space-y-4 pt-4">
                  <div class="grid grid-cols-1 sm:grid-cols-3 gap-2 items-center max-w-2xl">
                    <input pInputText [(ngModel)]="docForm.category" placeholder="Category (CV / Degree)" class="text-xs" />
                    <input pInputText [(ngModel)]="docForm.name" placeholder="Document Title" class="text-xs" />
                    <input type="file" (change)="uploadDocument($event)" class="text-xs" />
                  </div>
                  @if (f.documents.length === 0) {
                    <app-empty-state title="No faculty documents uploaded" description="Upload degree certificates, ID proofs, or appointment letters." icon="pi pi-folder" />
                  } @else {
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                      @for (doc of f.documents; track doc.id) {
                        <div class="surface-card p-3 flex items-center justify-between text-xs">
                          <div class="min-w-0">
                            <div class="font-semibold truncate">{{ doc.documentName }} ({{ doc.documentCategory }})</div>
                            <div class="text-[var(--text-secondary)] truncate">{{ doc.fileName }}</div>
                          </div>
                          <div class="flex items-center gap-1 shrink-0">
                            <app-status-badge [label]="doc.status" [tone]="doc.status === 'Verified' ? 'success' : 'warning'" />
                            @if (doc.status !== 'Verified') {
                              <p-button label="Verify" [text]="true" size="small" (onClick)="verifyDocument(doc)" />
                            }
                            <p-button icon="pi pi-download" [text]="true" size="small" (onClick)="downloadDocument(doc)" />
                          </div>
                        </div>
                      }
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="performance">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Add Performance Administrative Record</h3>
                    <p-select [options]="perfTypes" [(ngModel)]="perfForm.recordType" styleClass="w-full text-xs" />
                    <input pInputText [(ngModel)]="perfForm.reviewPeriodLabel" placeholder="Period (e.g. AY 2026-27)" class="w-full text-xs" />
                    <input pInputText [(ngModel)]="perfForm.title" placeholder="Title *" class="w-full text-xs" />
                    <div class="grid grid-cols-2 gap-2">
                      <input type="number" pInputText [(ngModel)]="perfForm.score" placeholder="Score (0-100)" class="text-xs" />
                      <input pInputText [(ngModel)]="perfForm.ratingLabel" placeholder="Rating (Exceeds)" class="text-xs" />
                    </div>
                    <textarea pTextarea rows="3" [(ngModel)]="perfForm.summary" placeholder="Appraisal / audit summary *" class="w-full text-xs"></textarea>
                    <p-button label="Record Review" icon="pi pi-check" size="small" [disabled]="!perfForm.title || !perfForm.summary" (onClick)="addPerformanceRecord()" />
                  </div>

                  <div class="lg:col-span-2 space-y-3">
                    @if (performanceRecords().length === 0) {
                      <app-empty-state title="No performance records" description="Log annual appraisals, teaching audits, or research commendations." icon="pi pi-chart-line" />
                    } @else {
                      @for (pr of performanceRecords(); track pr.id) {
                        <div class="surface-card p-4 space-y-1.5">
                          <div class="flex items-center justify-between gap-2">
                            <span class="font-semibold text-sm">{{ pr.title }}</span>
                            <div class="flex items-center gap-2">
                              @if (pr.score !== null && pr.score !== undefined) {
                                <span class="font-mono text-xs font-semibold">{{ pr.score }}/{{ pr.maxScore ?? 100 }}</span>
                              }
                              <app-status-badge [label]="pr.recordType" tone="info" [dot]="false" />
                            </div>
                          </div>
                          <p class="text-xs text-[var(--text-secondary)] m-0">{{ pr.summary }}</p>
                          <div class="text-[11px] text-[var(--text-muted)]">{{ pr.reviewPeriodLabel }} · {{ pr.ratingLabel || pr.status }} · By {{ pr.reviewedBy }}</div>
                        </div>
                      }
                    }
                  </div>
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        </section>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="statusModalOpen" header="Update Faculty Status" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-4">
          <p-select [options]="['Active', 'Onboarding', 'OnLeave', 'Sabbatical', 'Suspended', 'Resigned', 'Retired']" [(ngModel)]="statusForm.status" styleClass="w-full" />
          <textarea pTextarea rows="3" [(ngModel)]="statusForm.reason" placeholder="Reason / remarks" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="statusModalOpen = false" />
            <p-button label="Update Status" icon="pi pi-check" (onClick)="saveStatus()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class FacultyProfilePage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly facultyApi = inject(FacultyApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  private facultyId = '';
  protected activeTab = 'profile';
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly faculty = signal<FacultyDetail | null>(null);
  protected readonly subjectAllocs = signal<FacultySubjectAllocation[]>([]);
  protected readonly classAllocs = signal<FacultyClassAllocation[]>([]);
  protected readonly timetableSlots = signal<FacultyTimetableSlot[]>([]);
  protected readonly performanceRecords = signal<FacultyPerformanceRecord[]>([]);

  protected readonly departments = signal<Department[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly sections = signal<Section[]>([]);
  protected readonly subjects = signal<Subject[]>([]);

  protected statusModalOpen = false;
  protected statusForm: { status: FacultyStatus; reason: string } = { status: 'Active', reason: '' };

  protected profileForm = {
    firstName: '',
    lastName: '',
    phoneNumber: '',
    officeLocation: '',
    specialization: '',
    addressLine1: '',
    city: '',
    state: '',
    country: ''
  };

  protected deptForm = { departmentId: '', roleTitle: 'Faculty' };
  protected qualForm = { degreeName: '', fieldOfStudy: '', institution: '', completionYear: 2020 };
  protected histForm = { organizationName: '', roleTitle: '', startDate: '2022-01-01', endDate: '2025-12-31' };
  protected subjAllocForm = { academicYearId: '', courseId: '', subjectId: '', sectionId: null as string | null, weeklyHours: 4 };
  protected classAllocForm = { academicYearId: '', sectionId: '', roleLabel: 'Class Advisor' };
  protected slotForm = { dayOfWeek: 1, courseId: '', subjectName: '', startTime: '09:00', endTime: '10:00', roomLabel: '' };
  protected docForm = { category: 'Credential', name: 'Degree Certificate' };

  protected readonly perfTypes: PerformanceRecordType[] = [
    'AnnualAppraisal',
    'TeachingAudit',
    'ResearchPublication',
    'GrantAward',
    'PeerObservation',
    'Commendation',
    'AdvisoryNote'
  ];
  protected perfForm: {
    recordType: PerformanceRecordType;
    reviewPeriodLabel: string;
    title: string;
    summary: string;
    score: number | null;
    ratingLabel: string;
  } = {
    recordType: 'AnnualAppraisal',
    reviewPeriodLabel: 'AY 2026-27',
    title: '',
    summary: '',
    score: 92,
    ratingLabel: 'Exceeds Expectations'
  };

  protected readonly dayOptions = [
    { label: 'Monday', value: 1 },
    { label: 'Tuesday', value: 2 },
    { label: 'Wednesday', value: 3 },
    { label: 'Thursday', value: 4 },
    { label: 'Friday', value: 5 },
    { label: 'Saturday', value: 6 }
  ];

  async ngOnInit(): Promise<void> {
    this.facultyId = this.route.snapshot.paramMap.get('facultyId') ?? '';
    await this.context.ensureInitialized();
    await this.loadProfile();
  }

  async loadProfile(): Promise<void> {
    if (!this.facultyId) return;
    this.loading.set(true);
    this.error.set(null);

    try {
      const detail = await firstValueFrom(
        this.facultyApi.getFacultyDetail(this.facultyId, this.context.selectedCollegeId())
      );
      this.faculty.set(detail);
      const tid = detail.tenantId;
      this.statusForm = { status: detail.status, reason: detail.statusReason ?? '' };
      this.profileForm = {
        firstName: detail.firstName,
        lastName: detail.lastName,
        phoneNumber: detail.phoneNumber,
        officeLocation: detail.officeLocation ?? '',
        specialization: detail.specialization ?? '',
        addressLine1: detail.addressLine1,
        city: detail.city,
        state: detail.state,
        country: detail.country
      };

      const [sa, ca, ts, pr, depts, crs, br, ay, sem, sec, sub] = await Promise.all([
        firstValueFrom(this.facultyApi.getSubjectAllocations(tid, this.facultyId)),
        firstValueFrom(this.facultyApi.getClassAllocations(tid, this.facultyId)),
        firstValueFrom(this.facultyApi.getTimetableSlots(tid, this.facultyId)),
        firstValueFrom(this.facultyApi.getPerformanceRecords(tid, this.facultyId)),
        firstValueFrom(this.adminApi.getDepartments({ collegeId: tid, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getCourses({ collegeId: tid, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getBranches({ collegeId: tid, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId: tid, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId: tid, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getSections({ collegeId: tid, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getSubjects({ collegeId: tid, pageNumber: 1, pageSize: 100 }))
      ]);

      this.subjectAllocs.set(sa);
      this.classAllocs.set(ca);
      this.timetableSlots.set(ts);
      this.performanceRecords.set(pr);
      this.departments.set(depts.items);
      this.courses.set(crs.items);
      this.branches.set(br.items);
      this.academicYears.set(ay.items);
      this.semesters.set(sem.items);
      this.sections.set(sec.items);
      this.subjects.set(sub.items);

      this.subjAllocForm.academicYearId = ay.items[0]?.id ?? '';
      this.subjAllocForm.courseId = crs.items[0]?.id ?? '';
      this.subjAllocForm.subjectId = sub.items[0]?.id ?? '';
      this.classAllocForm.academicYearId = ay.items[0]?.id ?? '';
      this.classAllocForm.sectionId = sec.items[0]?.id ?? '';
      this.slotForm.courseId = crs.items[0]?.id ?? '';
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  workloadPercent(f: FacultyDetail): number {
    return f.maxWeeklyHours > 0
      ? Math.min(100, Math.round((f.allocatedWeeklyHours / f.maxWeeklyHours) * 100))
      : 0;
  }

  async completeOnboarding(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.completeOnboarding(f.id, f.tenantId));
    this.toast.success('Onboarding completed', `${f.fullName} is now Active.`);
    await this.loadProfile();
  }

  async saveStatus(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(
      this.facultyApi.updateStatus(f.id, {
        collegeId: f.tenantId,
        status: this.statusForm.status,
        reason: this.statusForm.reason || null
      })
    );
    this.statusModalOpen = false;
    await this.loadProfile();
  }

  async saveProfile(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.facultyApi.updateProfile(f.id, {
          collegeId: f.tenantId,
          firstName: this.profileForm.firstName,
          middleName: f.middleName,
          lastName: this.profileForm.lastName,
          phoneNumber: this.profileForm.phoneNumber,
          alternatePhone: f.alternatePhone,
          dateOfBirth: f.dateOfBirth,
          gender: f.gender,
          addressLine1: this.profileForm.addressLine1,
          city: this.profileForm.city,
          state: this.profileForm.state,
          country: this.profileForm.country,
          postalCode: f.postalCode,
          specialization: this.profileForm.specialization || null,
          officeLocation: this.profileForm.officeLocation || null,
          photoUrl: f.photoUrl
        })
      );
      this.toast.success('Profile saved', 'Faculty profile updated.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async addDeptAssignment(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(
      this.facultyApi.addDepartmentAssignment(f.id, {
        collegeId: f.tenantId,
        departmentId: this.deptForm.departmentId,
        roleTitle: this.deptForm.roleTitle,
        isPrimary: f.departmentAssignments.length === 0,
        effectiveFrom: new Date().toISOString().slice(0, 10)
      })
    );
    await this.loadProfile();
  }

  async removeDeptAssignment(id: string): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.deleteDepartmentAssignment(f.id, id, f.tenantId));
    await this.loadProfile();
  }

  async addQualification(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(
      this.facultyApi.upsertQualification(f.id, {
        collegeId: f.tenantId,
        degreeName: this.qualForm.degreeName,
        fieldOfStudy: this.qualForm.fieldOfStudy,
        institution: this.qualForm.institution,
        completionYear: Number(this.qualForm.completionYear),
        isHighestQualification: f.qualifications.length === 0
      })
    );
    this.qualForm = { degreeName: '', fieldOfStudy: '', institution: '', completionYear: 2020 };
    await this.loadProfile();
  }

  async removeQualification(id: string): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.deleteQualification(f.id, id, f.tenantId));
    await this.loadProfile();
  }

  async addHistory(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(
      this.facultyApi.upsertEmploymentHistory(f.id, {
        collegeId: f.tenantId,
        organizationName: this.histForm.organizationName,
        roleTitle: this.histForm.roleTitle,
        startDate: this.histForm.startDate,
        endDate: this.histForm.endDate,
        isCurrent: false
      })
    );
    this.histForm.organizationName = '';
    this.histForm.roleTitle = '';
    await this.loadProfile();
  }

  async removeHistory(id: string): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.deleteEmploymentHistory(f.id, id, f.tenantId));
    await this.loadProfile();
  }

  async addSubjectAlloc(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    try {
      await firstValueFrom(
        this.facultyApi.createSubjectAllocation(f.id, {
          collegeId: f.tenantId,
          academicYearId: this.subjAllocForm.academicYearId,
          courseId: this.subjAllocForm.courseId,
          subjectId: this.subjAllocForm.subjectId,
          sectionId: this.subjAllocForm.sectionId,
          weeklyHours: Number(this.subjAllocForm.weeklyHours),
          isPrimaryInstructor: true
        })
      );
      this.toast.success('Subject allocated', 'Workload updated.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Allocation failed', parseApiError(err).detail);
    }
  }

  async removeSubjectAlloc(id: string): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.deleteSubjectAllocation(id, f.tenantId));
    await this.loadProfile();
  }

  async addClassAlloc(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    try {
      await firstValueFrom(
        this.facultyApi.createClassAllocation(f.id, {
          collegeId: f.tenantId,
          academicYearId: this.classAllocForm.academicYearId,
          sectionId: this.classAllocForm.sectionId,
          roleLabel: this.classAllocForm.roleLabel,
          isClassAdvisor: true
        })
      );
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Allocation failed', parseApiError(err).detail);
    }
  }

  async removeClassAlloc(id: string): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.deleteClassAllocation(id, f.tenantId));
    await this.loadProfile();
  }

  async addSlot(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    try {
      await firstValueFrom(
        this.facultyApi.createTimetableSlot(f.id, {
          collegeId: f.tenantId,
          courseId: this.slotForm.courseId,
          subjectName: this.slotForm.subjectName,
          roomLabel: this.slotForm.roomLabel || null,
          dayOfWeek: Number(this.slotForm.dayOfWeek),
          startTime: `${this.slotForm.startTime}:00`,
          endTime: `${this.slotForm.endTime}:00`,
          sessionType: 'Lecture'
        })
      );
      this.slotForm.subjectName = '';
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Schedule conflict', parseApiError(err).detail);
    }
  }

  async removeSlot(id: string): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.deleteTimetableSlot(id, f.tenantId));
    await this.loadProfile();
  }

  async uploadDocument(event: Event): Promise<void> {
    const f = this.faculty();
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!f || !file) return;
    await firstValueFrom(
      this.facultyApi.uploadDocument(f.id, f.tenantId, this.docForm.category, this.docForm.name, file)
    );
    await this.loadProfile();
  }

  async verifyDocument(doc: FacultyDocument): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(this.facultyApi.verifyDocument(doc.id, f.tenantId, 'Verified', 'Verified by HR'));
    await this.loadProfile();
  }

  async downloadDocument(doc: FacultyDocument): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    const blob = await firstValueFrom(this.facultyApi.downloadDocument(doc.id, f.tenantId));
    this.adminApi.downloadBlob(blob, doc.fileName);
  }

  async addPerformanceRecord(): Promise<void> {
    const f = this.faculty();
    if (!f) return;
    await firstValueFrom(
      this.facultyApi.createPerformanceRecord(f.id, {
        collegeId: f.tenantId,
        academicYearId: this.academicYears()[0]?.id ?? null,
        recordType: this.perfForm.recordType,
        reviewPeriodLabel: this.perfForm.reviewPeriodLabel,
        title: this.perfForm.title,
        summary: this.perfForm.summary,
        score: this.perfForm.score,
        maxScore: 100,
        ratingLabel: this.perfForm.ratingLabel || null,
        status: 'Finalized',
        recordedDate: new Date().toISOString().slice(0, 10)
      })
    );
    this.perfForm.title = '';
    this.perfForm.summary = '';
    this.toast.success('Record logged', 'Performance administrative record saved.');
    await this.loadProfile();
  }

  statusTone(status: FacultyStatus): BadgeTone {
    switch (status) {
      case 'Active': return 'success';
      case 'Onboarding': return 'info';
      case 'OnLeave':
      case 'Sabbatical': return 'warning';
      case 'Suspended':
      case 'Resigned': return 'danger';
      case 'Retired': return 'neutral';
    }
  }
}
