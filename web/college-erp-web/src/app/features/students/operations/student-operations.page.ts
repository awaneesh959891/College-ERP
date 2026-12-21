import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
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
import { AcademicYear, Section, Semester } from '@core/admin/admin.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import {
  CertificateType,
  DisciplinaryStatus,
  StudentCertificate,
  StudentDisciplinaryRecord,
  StudentListItem,
  StudentRequestItem,
  StudentRequestStatus
} from '@core/students/students.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-student-operations-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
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
        eyebrow="Student Lifecycle Hub"
        title="Promotions, Requests, Certificates & Disciplinary"
        subtitle="Execute cohort promotions, process student service requests, issue/verify official certificates, and resolve disciplinary cases."
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/students/directory" class="no-underline">
            <p-button label="Student Directory" icon="pi pi-users" severity="secondary" [outlined]="true" size="small" />
          </a>
          <p-button label="Refresh All" icon="pi pi-refresh" severity="secondary" [outlined]="true" size="small" (onClick)="loadAll()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else {
        <section class="surface-card p-5">
          <p-tabs [(value)]="activeTab">
            <p-tablist>
              <p-tab value="requests">Student Requests ({{ requests().length }})</p-tab>
              <p-tab value="certificates">Certificates Registry ({{ certificates().length }})</p-tab>
              <p-tab value="disciplinary">Disciplinary Records ({{ disciplinary().length }})</p-tab>
              <p-tab value="promote">Batch Promotion ({{ activeStudents().length }} Active)</p-tab>
            </p-tablist>

            <p-tabpanels>
              <p-tabpanel value="requests">
                <div class="space-y-4 pt-4">
                  <div class="flex flex-wrap items-center justify-between gap-3">
                    <div class="flex flex-wrap items-center gap-2">
                      <input pInputText [(ngModel)]="requestSearch" placeholder="Search request # or subject..." class="w-60 text-sm" (keyup.enter)="loadRequests()" />
                      <p-select
                        [options]="requestStatusOptions"
                        optionLabel="label"
                        optionValue="value"
                        [(ngModel)]="requestStatusFilter"
                        (ngModelChange)="loadRequests()"
                        [showClear]="true"
                        placeholder="All statuses"
                        styleClass="w-44 text-sm"
                      />
                    </div>
                  </div>

                  @if (loading()) {
                    <app-skeleton-loader preset="table" [rows]="4" />
                  } @else if (requests().length === 0) {
                    <app-empty-state title="No student requests" description="Requests submitted from the student portal or staff will appear here." icon="pi pi-inbox" />
                  } @else {
                    <div class="space-y-3">
                      @for (req of requests(); track req.id) {
                        <div class="surface-card p-4 flex flex-col lg:flex-row lg:items-center justify-between gap-4">
                          <div class="space-y-1 min-w-0">
                            <div class="flex flex-wrap items-center gap-2">
                              <span class="font-mono text-xs font-semibold text-[var(--text-brand)]">{{ req.requestNumber }}</span>
                              <span class="font-semibold text-sm text-[var(--text-primary)]">{{ req.subject }}</span>
                              <app-status-badge [label]="req.status" [tone]="requestTone(req.status)" />
                              <app-status-badge [label]="req.priority" [tone]="req.priority === 'Urgent' || req.priority === 'High' ? 'warning' : 'neutral'" [dot]="false" />
                            </div>
                            <p class="text-xs text-[var(--text-secondary)] m-0">
                              <a [routerLink]="['/students/profile', req.studentId]" class="font-medium text-[var(--text-brand)] no-underline hover:underline">
                                {{ req.studentName }} ({{ req.studentIdNumber }})
                              </a>
                              · {{ req.category }} · Submitted {{ req.submittedAtUtc | date: 'mediumDate' }}
                            </p>
                            <p class="text-xs text-[var(--text-primary)] m-0 pt-1">{{ req.description }}</p>
                            @if (req.resolutionNotes) {
                              <p class="text-xs text-emerald-700 dark:text-emerald-400 m-0">Resolution: {{ req.resolutionNotes }}</p>
                            }
                          </div>

                          <div class="flex flex-wrap items-center gap-2 shrink-0">
                            <p-button label="Review / Update" icon="pi pi-pencil" size="small" [outlined]="true" (onClick)="openRequestModal(req)" />
                          </div>
                        </div>
                      }
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="certificates">
                <div class="space-y-4 pt-4">
                  <div class="flex flex-wrap items-center justify-between gap-3">
                    <input pInputText [(ngModel)]="certSearch" placeholder="Search certificate # or title..." class="w-64 text-sm" (keyup.enter)="loadCertificates()" />
                    <p-button label="Issue Certificate" icon="pi pi-verified" size="small" (onClick)="openIssueCertModal()" />
                  </div>

                  @if (certificates().length === 0) {
                    <app-empty-state title="No certificates issued yet" description="Issue Bonafide, Transfer, Study, or Character certificates." icon="pi pi-verified" />
                  } @else {
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                      @for (cert of certificates(); track cert.id) {
                        <article class="surface-card p-4 space-y-3">
                          <div class="flex items-start justify-between gap-2">
                            <div>
                              <div class="text-xs font-mono text-[var(--text-brand)]">{{ cert.certificateNumber }}</div>
                              <h3 class="text-sm font-semibold m-0 mt-0.5">{{ cert.title }}</h3>
                              <p class="text-xs text-[var(--text-secondary)] m-0">
                                {{ cert.studentName }} ({{ cert.studentIdNumber }}) · {{ cert.certificateType }}
                              </p>
                            </div>
                            <app-status-badge [label]="cert.status" [tone]="cert.status === 'Issued' ? 'success' : 'danger'" />
                          </div>

                          <p class="text-xs text-[var(--text-primary)] bg-[var(--surface-muted)] rounded-lg p-3 m-0 leading-relaxed">
                            {{ cert.renderedBody }}
                          </p>

                          <div class="flex items-center justify-between text-[11px] text-[var(--text-muted)]">
                            <span>Verification: <code class="font-mono-code">{{ cert.verificationCode }}</code> · {{ cert.issuedDate }}</span>
                            @if (cert.status === 'Issued') {
                              <p-button label="Revoke" severity="danger" [text]="true" size="small" (onClick)="revokeCertificate(cert)" />
                            }
                          </div>
                        </article>
                      }
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="disciplinary">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    <p-button label="Log Disciplinary Incident" icon="pi pi-exclamation-triangle" size="small" severity="warn" (onClick)="openDisciplinaryModal()" />
                  </div>

                  @if (disciplinary().length === 0) {
                    <app-empty-state title="Clean disciplinary slate" description="No disciplinary incidents recorded for this college." icon="pi pi-shield" />
                  } @else {
                    <div class="space-y-3">
                      @for (rec of disciplinary(); track rec.id) {
                        <div class="surface-card p-4 flex flex-col md:flex-row md:items-center justify-between gap-4">
                          <div class="space-y-1">
                            <div class="flex flex-wrap items-center gap-2">
                              <span class="font-mono text-xs text-[var(--text-brand)]">{{ rec.incidentCode }}</span>
                              <span class="font-semibold text-sm">{{ rec.title }}</span>
                              <app-status-badge [label]="rec.severity" [tone]="rec.severity === 'Critical' || rec.severity === 'Major' ? 'danger' : 'warning'" />
                              <app-status-badge [label]="rec.status" [tone]="rec.status === 'Resolved' || rec.status === 'Dismissed' ? 'success' : 'info'" />
                            </div>
                            <p class="text-xs text-[var(--text-secondary)] m-0">
                              {{ rec.studentName }} ({{ rec.studentIdNumber }}) · Incident Date: {{ rec.incidentDate }} · Reported by {{ rec.reportedBy }}
                            </p>
                            <p class="text-xs text-[var(--text-primary)] m-0">{{ rec.description }}</p>
                          </div>
                          @if (rec.status !== 'Resolved' && rec.status !== 'Dismissed') {
                            <p-button label="Resolve" icon="pi pi-check" size="small" [outlined]="true" (onClick)="resolveDisciplinary(rec)" />
                          }
                        </div>
                      }
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel value="promote">
                <div class="space-y-5 pt-4">
                  <div class="rounded-xl bg-[var(--surface-muted)] p-4 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 items-end">
                    <div>
                      <label for="bp-ay" class="block text-xs font-medium mb-1">Target Academic Year *</label>
                      <p-select inputId="bp-ay" [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="batchPromote.targetAcademicYearId" placeholder="Select year" styleClass="w-full text-sm" />
                    </div>
                    <div>
                      <label for="bp-sem" class="block text-xs font-medium mb-1">Target Semester</label>
                      <p-select inputId="bp-sem" [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="batchPromote.targetSemesterId" [showClear]="true" placeholder="Optional semester" styleClass="w-full text-sm" />
                    </div>
                    <div>
                      <label for="bp-sec" class="block text-xs font-medium mb-1">Target Section</label>
                      <p-select inputId="bp-sec" [options]="sections()" optionLabel="name" optionValue="id" [(ngModel)]="batchPromote.targetSectionId" [showClear]="true" placeholder="Keep current" styleClass="w-full text-sm" />
                    </div>
                    <div>
                      <label for="bp-yr" class="block text-xs font-medium mb-1">Target Year of Study *</label>
                      <input id="bp-yr" type="number" min="1" max="10" pInputText [(ngModel)]="batchPromote.targetYearOfStudy" class="w-full text-sm" />
                    </div>
                    <div>
                      <p-button
                        [label]="'Promote Selected (' + selectedStudentIds().length + ')'"
                        icon="pi pi-arrow-up-right"
                        [disabled]="selectedStudentIds().length === 0 || !batchPromote.targetAcademicYearId || saving()"
                        [loading]="saving()"
                        (onClick)="runBatchPromote()"
                      />
                    </div>
                  </div>

                  @if (activeStudents().length === 0) {
                    <app-empty-state title="No active students available" description="Enroll students first to promote them to the next academic term." icon="pi pi-users" />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm border-collapse">
                        <thead>
                          <tr class="text-left text-xs uppercase text-[var(--text-muted)] border-b border-[var(--border-subtle)]">
                            <th class="py-2 pr-3 w-10">
                              <p-checkbox [binary]="true" [ngModel]="allActiveSelected()" (ngModelChange)="toggleSelectAll($event)" />
                            </th>
                            <th class="py-2 pr-3">Student ID</th>
                            <th class="py-2 pr-3">Student Name</th>
                            <th class="py-2 pr-3">Course / Batch</th>
                            <th class="py-2 pr-3">Current Year</th>
                            <th class="py-2 pr-3">CGPA / Attendance</th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (stu of activeStudents(); track stu.id) {
                            <tr class="border-b border-[var(--border-subtle)] hover:bg-[var(--surface-hover)]">
                              <td class="py-2.5 pr-3">
                                <p-checkbox [binary]="true" [ngModel]="isSelected(stu.id)" (ngModelChange)="toggleStudentSelection(stu.id, $event)" />
                              </td>
                              <td class="py-2.5 pr-3 font-mono text-xs text-[var(--text-brand)]">{{ stu.studentIdNumber }}</td>
                              <td class="py-2.5 pr-3 font-medium">{{ stu.fullName }}</td>
                              <td class="py-2.5 pr-3 text-xs text-[var(--text-secondary)]">{{ stu.courseName }} · {{ stu.batchLabel }}</td>
                              <td class="py-2.5 pr-3 text-xs">Year {{ stu.currentYearOfStudy }}</td>
                              <td class="py-2.5 pr-3 text-xs">{{ stu.cumulativeGpa | number: '1.2-2' }} CGPA · {{ stu.attendancePercentage | number: '1.0-1' }}%</td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </div>
                  }
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        </section>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="requestModalOpen" header="Process Student Request" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        @if (editingRequest()) {
          <div class="space-y-4">
            <div class="text-xs text-[var(--text-secondary)]">
              <strong class="text-[var(--text-primary)]">{{ editingRequest()!.requestNumber }}</strong> · {{ editingRequest()!.studentName }}
            </div>
            <div>
              <label for="req-status" class="block text-xs font-medium mb-1">Status</label>
              <p-select inputId="req-status" [options]="requestStatusOptions" optionLabel="label" optionValue="value" [(ngModel)]="requestForm.status" styleClass="w-full" />
            </div>
            <div>
              <label for="req-assignee" class="block text-xs font-medium mb-1">Assigned To</label>
              <input id="req-assignee" pInputText [(ngModel)]="requestForm.assignedTo" class="w-full" placeholder="Registrar / Department Office" />
            </div>
            <div>
              <label for="req-notes" class="block text-xs font-medium mb-1">Resolution Notes</label>
              <textarea id="req-notes" pTextarea rows="3" [(ngModel)]="requestForm.resolutionNotes" class="w-full"></textarea>
            </div>
            <div class="flex justify-end gap-2">
              <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="requestModalOpen = false" />
              <p-button label="Save Decision" icon="pi pi-check" [loading]="saving()" (onClick)="saveRequestDecision()" />
            </div>
          </div>
        }
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="certModalOpen" header="Issue Student Certificate" [modal]="true" [style]="{ width: '34rem', maxWidth: '94vw' }">
        <div class="space-y-4">
          <div>
            <label for="crt-stu" class="block text-xs font-medium mb-1">Student *</label>
            <p-select inputId="crt-stu" [options]="allStudents()" optionLabel="fullName" optionValue="id" [(ngModel)]="certForm.studentId" [filter]="true" placeholder="Select student" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label for="crt-type" class="block text-xs font-medium mb-1">Certificate Type</label>
              <p-select inputId="crt-type" [options]="certTypeOptions" optionLabel="label" optionValue="value" [(ngModel)]="certForm.certificateType" styleClass="w-full" />
            </div>
            <div>
              <label for="crt-title" class="block text-xs font-medium mb-1">Title *</label>
              <input id="crt-title" pInputText [(ngModel)]="certForm.title" class="w-full" placeholder="Bonafide Student Certificate" />
            </div>
          </div>
          <div>
            <label for="crt-purpose" class="block text-xs font-medium mb-1">Purpose *</label>
            <input id="crt-purpose" pInputText [(ngModel)]="certForm.purpose" class="w-full" placeholder="Visa / Education Loan / Passport Verification" />
          </div>
          <div>
            <label for="crt-body" class="block text-xs font-medium mb-1">Custom Template Text (optional)</label>
            <textarea id="crt-body" pTextarea rows="3" [(ngModel)]="certForm.customBody" class="w-full" placeholder="Leave blank for standard institutional certificate wording..."></textarea>
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="certModalOpen = false" />
            <p-button label="Issue Certificate" icon="pi pi-verified" [loading]="saving()" [disabled]="!certForm.studentId || !certForm.title || !certForm.purpose" (onClick)="saveCertificate()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="discModalOpen" header="Log Disciplinary Incident" [modal]="true" [style]="{ width: '34rem', maxWidth: '94vw' }">
        <div class="space-y-4">
          <div>
            <label for="dsc-stu" class="block text-xs font-medium mb-1">Student *</label>
            <p-select inputId="dsc-stu" [options]="allStudents()" optionLabel="fullName" optionValue="id" [(ngModel)]="discForm.studentId" [filter]="true" placeholder="Select student" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label for="dsc-sev" class="block text-xs font-medium mb-1">Severity</label>
              <p-select inputId="dsc-sev" [options]="['Minor', 'Moderate', 'Major', 'Critical']" [(ngModel)]="discForm.severity" styleClass="w-full" />
            </div>
            <div>
              <label for="dsc-date" class="block text-xs font-medium mb-1">Incident Date</label>
              <input id="dsc-date" type="date" pInputText [(ngModel)]="discForm.incidentDate" class="w-full" />
            </div>
          </div>
          <div>
            <label for="dsc-title" class="block text-xs font-medium mb-1">Title *</label>
            <input id="dsc-title" pInputText [(ngModel)]="discForm.title" class="w-full" />
          </div>
          <div>
            <label for="dsc-desc" class="block text-xs font-medium mb-1">Description *</label>
            <textarea id="dsc-desc" pTextarea rows="3" [(ngModel)]="discForm.description" class="w-full"></textarea>
          </div>
          <div>
            <label for="dsc-act" class="block text-xs font-medium mb-1">Action Taken</label>
            <input id="dsc-act" pInputText [(ngModel)]="discForm.actionTaken" class="w-full" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="discModalOpen = false" />
            <p-button label="Record Incident" icon="pi pi-check" [loading]="saving()" [disabled]="!discForm.studentId || !discForm.title || !discForm.description" (onClick)="saveDisciplinary()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class StudentOperationsPage implements OnInit {
  private readonly studentsApi = inject(StudentsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected activeTab = 'requests';
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly requests = signal<StudentRequestItem[]>([]);
  protected readonly certificates = signal<StudentCertificate[]>([]);
  protected readonly disciplinary = signal<StudentDisciplinaryRecord[]>([]);
  protected readonly allStudents = signal<StudentListItem[]>([]);
  protected readonly activeStudents = computed(() =>
    this.allStudents().filter((s) => s.status === 'Active')
  );

  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly sections = signal<Section[]>([]);
  protected readonly selectedStudentIds = signal<string[]>([]);
  protected readonly editingRequest = signal<StudentRequestItem | null>(null);

  protected requestSearch = '';
  protected requestStatusFilter: StudentRequestStatus | null = null;
  protected certSearch = '';

  protected requestModalOpen = false;
  protected certModalOpen = false;
  protected discModalOpen = false;

  protected requestForm: {
    status: StudentRequestStatus;
    assignedTo: string;
    resolutionNotes: string;
  } = {
    status: 'InReview',
    assignedTo: '',
    resolutionNotes: ''
  };

  protected certForm: {
    studentId: string;
    certificateType: CertificateType;
    title: string;
    purpose: string;
    customBody: string;
  } = {
    studentId: '',
    certificateType: 'Bonafide',
    title: 'Bonafide Student Certificate',
    purpose: 'General Institutional Verification',
    customBody: ''
  };

  protected discForm: {
    studentId: string;
    title: string;
    description: string;
    incidentDate: string;
    severity: 'Minor' | 'Moderate' | 'Major' | 'Critical';
    actionTaken: string;
  } = {
    studentId: '',
    title: '',
    description: '',
    incidentDate: new Date().toISOString().slice(0, 10),
    severity: 'Minor',
    actionTaken: ''
  };

  protected batchPromote = {
    targetAcademicYearId: '',
    targetSemesterId: null as string | null,
    targetSectionId: null as string | null,
    targetYearOfStudy: 2,
    remarks: 'End-of-year cohort promotion'
  };

  protected readonly requestStatusOptions: { label: string; value: StudentRequestStatus }[] = [
    { label: 'Submitted', value: 'Submitted' },
    { label: 'In Review', value: 'InReview' },
    { label: 'Approved', value: 'Approved' },
    { label: 'Completed', value: 'Completed' },
    { label: 'Rejected', value: 'Rejected' }
  ];

  protected readonly certTypeOptions: { label: string; value: CertificateType }[] = [
    { label: 'Bonafide Certificate', value: 'Bonafide' },
    { label: 'Transfer Certificate', value: 'TransferCertificate' },
    { label: 'Character Certificate', value: 'CharacterCertificate' },
    { label: 'Study Certificate', value: 'StudyCertificate' },
    { label: 'Provisional Degree', value: 'ProvisionalDegree' },
    { label: 'Course Completion', value: 'CourseCompletion' },
    { label: 'Migration Certificate', value: 'MigrationCertificate' }
  ];

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const [reqs, certs, disc, stu, years, sems, secs] = await Promise.all([
        firstValueFrom(this.studentsApi.getRequests({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.studentsApi.getCertificates({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.studentsApi.getDisciplinaryRecords({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.studentsApi.getStudents({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getSections({ collegeId, pageNumber: 1, pageSize: 100 }))
      ]);

      this.requests.set(reqs.items);
      this.certificates.set(certs.items);
      this.disciplinary.set(disc.items);
      this.allStudents.set(stu.items);
      this.academicYears.set(years.items);
      this.semesters.set(sems.items);
      this.sections.set(secs.items);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadRequests(): Promise<void> {
    try {
      const res = await firstValueFrom(
        this.studentsApi.getRequests({
          collegeId: this.context.selectedCollegeId(),
          status: this.requestStatusFilter,
          searchTerm: this.requestSearch,
          pageNumber: 1,
          pageSize: 50
        })
      );
      this.requests.set(res.items);
    } catch (err) {
      this.toast.error('Failed to filter requests', parseApiError(err).detail);
    }
  }

  async loadCertificates(): Promise<void> {
    try {
      const res = await firstValueFrom(
        this.studentsApi.getCertificates({
          collegeId: this.context.selectedCollegeId(),
          searchTerm: this.certSearch,
          pageNumber: 1,
          pageSize: 50
        })
      );
      this.certificates.set(res.items);
    } catch (err) {
      this.toast.error('Failed to search certificates', parseApiError(err).detail);
    }
  }

  openRequestModal(req: StudentRequestItem): void {
    this.editingRequest.set(req);
    this.requestForm = {
      status: req.status,
      assignedTo: req.assignedTo ?? '',
      resolutionNotes: req.resolutionNotes ?? ''
    };
    this.requestModalOpen = true;
  }

  async saveRequestDecision(): Promise<void> {
    const req = this.editingRequest();
    if (!req) return;
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.studentsApi.updateRequestStatus(req.id, {
          collegeId: this.context.selectedCollegeId(),
          status: this.requestForm.status,
          assignedTo: this.requestForm.assignedTo || null,
          resolutionNotes: this.requestForm.resolutionNotes || null
        })
      );
      this.requestModalOpen = false;
      this.toast.success('Request updated', `${req.requestNumber} moved to ${this.requestForm.status}.`);
      await this.loadRequests();
    } catch (err) {
      this.toast.error('Update failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  openIssueCertModal(): void {
    this.certForm = {
      studentId: this.allStudents()[0]?.id ?? '',
      certificateType: 'Bonafide',
      title: 'Bonafide Student Certificate',
      purpose: 'General Institutional Verification',
      customBody: ''
    };
    this.certModalOpen = true;
  }

  async saveCertificate(): Promise<void> {
    this.saving.set(true);
    try {
      const cert = await firstValueFrom(
        this.studentsApi.issueCertificate(this.certForm.studentId, {
          collegeId: this.context.selectedCollegeId(),
          certificateType: this.certForm.certificateType,
          title: this.certForm.title,
          purpose: this.certForm.purpose,
          customBody: this.certForm.customBody || null
        })
      );
      this.certModalOpen = false;
      this.toast.success('Certificate issued', `${cert.certificateNumber} (${cert.verificationCode})`);
      await this.loadCertificates();
    } catch (err) {
      this.toast.error('Certificate error', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async revokeCertificate(cert: StudentCertificate): Promise<void> {
    try {
      await firstValueFrom(
        this.studentsApi.revokeCertificate(
          cert.id,
          this.context.selectedCollegeId(),
          'Revoked by college registrar'
        )
      );
      this.toast.info('Certificate revoked', cert.certificateNumber);
      await this.loadCertificates();
    } catch (err) {
      this.toast.error('Revocation failed', parseApiError(err).detail);
    }
  }

  openDisciplinaryModal(): void {
    this.discForm = {
      studentId: this.allStudents()[0]?.id ?? '',
      title: '',
      description: '',
      incidentDate: new Date().toISOString().slice(0, 10),
      severity: 'Minor',
      actionTaken: ''
    };
    this.discModalOpen = true;
  }

  async saveDisciplinary(): Promise<void> {
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.studentsApi.createDisciplinaryRecord(this.discForm.studentId, {
          collegeId: this.context.selectedCollegeId(),
          title: this.discForm.title,
          description: this.discForm.description,
          incidentDate: this.discForm.incidentDate,
          severity: this.discForm.severity,
          actionTaken: this.discForm.actionTaken || null
        })
      );
      this.discModalOpen = false;
      this.toast.success('Incident recorded', 'Disciplinary case logged.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Failed to record incident', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async resolveDisciplinary(rec: StudentDisciplinaryRecord): Promise<void> {
    try {
      await firstValueFrom(
        this.studentsApi.updateDisciplinaryRecord(rec.id, {
          collegeId: this.context.selectedCollegeId(),
          status: 'Resolved' as DisciplinaryStatus,
          actionTaken: rec.actionTaken ?? 'Reviewed and resolved by disciplinary committee'
        })
      );
      this.toast.success('Case resolved', rec.incidentCode);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Resolution failed', parseApiError(err).detail);
    }
  }

  isSelected(id: string): boolean {
    return this.selectedStudentIds().includes(id);
  }

  allActiveSelected(): boolean {
    const active = this.activeStudents();
    return active.length > 0 && this.selectedStudentIds().length === active.length;
  }

  toggleSelectAll(checked: boolean): void {
    this.selectedStudentIds.set(checked ? this.activeStudents().map((s) => s.id) : []);
  }

  toggleStudentSelection(id: string, checked: boolean): void {
    const set = new Set(this.selectedStudentIds());
    if (checked) {
      set.add(id);
    } else {
      set.delete(id);
    }
    this.selectedStudentIds.set(Array.from(set));
  }

  async runBatchPromote(): Promise<void> {
    this.saving.set(true);
    try {
      const res = await firstValueFrom(
        this.studentsApi.batchPromote({
          collegeId: this.context.selectedCollegeId(),
          studentIds: this.selectedStudentIds(),
          targetAcademicYearId: this.batchPromote.targetAcademicYearId,
          targetSemesterId: this.batchPromote.targetSemesterId,
          targetSectionId: this.batchPromote.targetSectionId,
          targetYearOfStudy: Number(this.batchPromote.targetYearOfStudy),
          remarks: this.batchPromote.remarks
        })
      );
      this.selectedStudentIds.set([]);
      this.toast.success('Batch promotion complete', `${res.promotedCount} promoted, ${res.skippedCount} skipped.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Batch promotion failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  requestTone(status: StudentRequestStatus): BadgeTone {
    switch (status) {
      case 'Completed':
      case 'Approved':
        return 'success';
      case 'InReview':
        return 'info';
      case 'Submitted':
        return 'warning';
      case 'Rejected':
        return 'danger';
      default:
        return 'neutral';
    }
  }
}
