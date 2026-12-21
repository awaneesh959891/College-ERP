import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable, firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { TabsModule } from 'primeng/tabs';
import { DrawerModule } from 'primeng/drawer';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import {
  AcademicYear,
  Branch,
  BulkImportResult,
  Classroom,
  Department,
  Section,
  Semester,
  Subject,
  SubjectType
} from '@core/admin/admin.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/services/notification.service';
import { ConfirmDialogService } from '@core/services/confirm-dialog.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import {
  DataTableColumn,
  DataTableComponent,
  DataTableQueryChange
} from '@shared/ui/data-table/data-table.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { BulkImportDialogComponent } from '@shared/ui/bulk-import-dialog/bulk-import-dialog.component';

type CurriculumTab = 'subjects' | 'sections';

@Component({
  selector: 'app-curriculum-sections-page',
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
    CheckboxModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    DataTableComponent,
    StatusBadgeComponent,
    BulkImportDialogComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        title="Curriculum & Sections"
        subtitle="Configure subjects, credit weights, evaluation rules, student sections, advisors, and classroom assignments."
      />

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
          <p-tab value="subjects">Subjects</p-tab>
          <p-tab value="sections">Sections & Batches</p-tab>
        </p-tablist>

        <p-tabpanels>
          <p-tabpanel value="subjects">
            <div class="pt-4 space-y-4">
              <div class="flex flex-wrap items-center gap-3">
                <label for="subj-dept-filter" class="text-xs font-medium text-[var(--text-secondary)]">
                  Department:
                </label>
                <p-select
                  inputId="subj-dept-filter"
                  [options]="departments()"
                  optionLabel="name"
                  optionValue="id"
                  [ngModel]="subjectDeptFilter()"
                  (ngModelChange)="subjectDeptFilter.set($event); loadSubjects()"
                  [showClear]="true"
                  placeholder="All Departments"
                  styleClass="w-56 text-xs"
                />
              </div>

              <app-data-table
                title="Subjects Catalog"
                subtitle="Theory, lab, elective, and project subjects"
                [columns]="subjectColumns"
                [rows]="asRecordRows(subjects())"
                [totalRecords]="subjectTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="subjectLoading()"
                [error]="subjectError()"
                searchPlaceholder="Search subject code or title..."
                (queryChange)="loadSubjects($event)"
                (retry)="loadSubjects()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportSubjects()"
                   />
                  @if (canManage()) {
                    <p-button
                      label="Import CSV"
                      icon="pi pi-upload"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      (onClick)="openImportSubjects()"
                     />
                    <p-button
                      label="New Subject"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openSubjectDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td>
                    <div class="font-medium">{{ row.name }}</div>
                    <div class="text-xs text-[var(--text-muted)]">
                      {{ row.departmentName }}{{ row.branchName ? ' · ' + row.branchName : '' }}
                    </div>
                  </td>
                  <td>Sem {{ row.semesterNumber }}</td>
                  <td><app-status-badge [label]="row.subjectType" tone="info" /></td>
                  <td>{{ row.credits }} cr ({{ row.weeklyHours }}h/wk)</td>
                  <td>{{ row.passingMarks }} / {{ row.maxMarks }}</td>
                  <td>
                    <app-status-badge
                      [label]="row.isActive ? 'Active' : 'Inactive'"
                      [tone]="row.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td class="text-right">
                    @if (canManage()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button
                          icon="pi pi-pencil"
                          severity="secondary"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Edit ' + row.name"
                          (onClick)="openSubjectDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteSubject(row)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <p-tabpanel value="sections">
            <div class="pt-4 space-y-4">
              <div class="flex flex-wrap items-center gap-3">
                <label for="sec-branch-filter" class="text-xs font-medium text-[var(--text-secondary)]">
                  Branch:
                </label>
                <p-select
                  inputId="sec-branch-filter"
                  [options]="branches()"
                  optionLabel="name"
                  optionValue="id"
                  [ngModel]="sectionBranchFilter()"
                  (ngModelChange)="sectionBranchFilter.set($event); loadSections()"
                  [showClear]="true"
                  placeholder="All Branches"
                  styleClass="w-56 text-xs"
                />
              </div>

              <app-data-table
                title="Sections & Cohorts"
                subtitle="Class sections per branch, academic year, and room"
                [columns]="sectionColumns"
                [rows]="asRecordRows(sections())"
                [totalRecords]="sectionTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="sectionLoading()"
                [error]="sectionError()"
                searchPlaceholder="Search sections..."
                (queryChange)="loadSections($event)"
                (retry)="loadSections()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportSections()"
                   />
                  @if (canManage()) {
                    <p-button
                      label="New Section"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openSectionDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>
                    <div>{{ row.branchName }}</div>
                    <div class="text-xs text-[var(--text-muted)]">
                      {{ row.academicYearName }}{{ row.semesterName ? ' · ' + row.semesterName : '' }}
                    </div>
                  </td>
                  <td>{{ row.maxStrength }}</td>
                  <td>{{ row.classAdvisorName || '—' }}</td>
                  <td>{{ row.defaultClassroomName || 'Unassigned' }}</td>
                  <td>
                    <app-status-badge
                      [label]="row.isActive ? 'Active' : 'Inactive'"
                      [tone]="row.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td class="text-right">
                    @if (canManage()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button
                          icon="pi pi-pencil"
                          severity="secondary"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Edit ' + row.name"
                          (onClick)="openSectionDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteSection(row)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>

      <!-- Subject Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="subjectDrawerOpen()"
        (visibleChange)="subjectDrawerOpen.set($event)"
        position="right"
        [header]="editingSubjectId() ? 'Edit Subject' : 'Create Subject'"
        styleClass="w-full sm:w-[32rem]"
      >
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="subj-dept" class="block text-sm font-medium">Department</label>
              <p-select
                inputId="subj-dept"
                [options]="departments()"
                optionLabel="name"
                optionValue="id"
                [(ngModel)]="subjectForm.departmentId"
                styleClass="w-full"
              />
            </div>
            <div class="space-y-1.5">
              <label for="subj-branch" class="block text-sm font-medium">Branch (optional)</label>
              <p-select
                inputId="subj-branch"
                [options]="branches()"
                optionLabel="name"
                optionValue="id"
                [(ngModel)]="subjectForm.branchId"
                [showClear]="true"
                placeholder="Common"
                styleClass="w-full"
              />
            </div>
          </div>

          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="subj-code" class="block text-sm font-medium">Code</label>
              <input id="subj-code" type="text" pInputText [(ngModel)]="subjectForm.code" [disabled]="!!editingSubjectId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="subj-type" class="block text-sm font-medium">Type</label>
              <p-select inputId="subj-type" [options]="subjectTypes" [(ngModel)]="subjectForm.subjectType" styleClass="w-full" />
            </div>
          </div>

          <div class="space-y-1.5">
            <label for="subj-name" class="block text-sm font-medium">Subject Title</label>
            <input id="subj-name" type="text" pInputText [(ngModel)]="subjectForm.name" class="w-full" />
          </div>

          <div class="grid grid-cols-4 gap-2">
            <div class="space-y-1.5">
              <label for="subj-sem" class="block text-xs font-medium">Sem #</label>
              <p-inputNumber inputId="subj-sem" [(ngModel)]="subjectForm.semesterNumber" [min]="1" [max]="16" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="subj-credits" class="block text-xs font-medium">Credits</label>
              <p-inputNumber inputId="subj-credits" [(ngModel)]="subjectForm.credits" [min]="0" [max]="20" [minFractionDigits]="0" [maxFractionDigits]="2" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="subj-hours" class="block text-xs font-medium">Hrs/Wk</label>
              <p-inputNumber inputId="subj-hours" [(ngModel)]="subjectForm.weeklyHours" [min]="1" [max]="40" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="subj-max" class="block text-xs font-medium">Max Marks</label>
              <p-inputNumber inputId="subj-max" [(ngModel)]="subjectForm.maxMarks" [min]="1" [max]="500" styleClass="w-full" />
            </div>
          </div>

          <div class="space-y-1.5">
            <label for="subj-pass" class="block text-sm font-medium">Passing Marks</label>
            <p-inputNumber inputId="subj-pass" [(ngModel)]="subjectForm.passingMarks" [min]="0" [max]="500" styleClass="w-full" />
          </div>

          <div class="flex flex-wrap gap-6 pt-1">
            <div class="flex items-center gap-2">
              <p-checkbox inputId="subj-elective" [(ngModel)]="subjectForm.isElective" [binary]="true" />
              <label for="subj-elective" class="text-sm font-medium">Elective subject</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="subj-active" [(ngModel)]="subjectForm.isActive" [binary]="true" />
              <label for="subj-active" class="text-sm font-medium">Active</label>
            </div>
          </div>

          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="subjectDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveSubject()" />
          </div>
        </div>
      </p-drawer>

      <!-- Section Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="sectionDrawerOpen()"
        (visibleChange)="sectionDrawerOpen.set($event)"
        position="right"
        [header]="editingSectionId() ? 'Edit Section' : 'Create Section'"
        styleClass="w-full sm:w-[32rem]"
      >
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="sec-branch" class="block text-sm font-medium">Branch</label>
              <p-select
                inputId="sec-branch"
                [options]="branches()"
                optionLabel="name"
                optionValue="id"
                [(ngModel)]="sectionForm.branchId"
                styleClass="w-full"
              />
            </div>
            <div class="space-y-1.5">
              <label for="sec-year" class="block text-sm font-medium">Academic Year</label>
              <p-select
                inputId="sec-year"
                [options]="academicYears()"
                optionLabel="name"
                optionValue="id"
                [(ngModel)]="sectionForm.academicYearId"
                styleClass="w-full"
              />
            </div>
          </div>

          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="sec-sem" class="block text-sm font-medium">Semester (optional)</label>
              <p-select
                inputId="sec-sem"
                [options]="semesters()"
                optionLabel="name"
                optionValue="id"
                [(ngModel)]="sectionForm.semesterId"
                [showClear]="true"
                styleClass="w-full"
              />
            </div>
            <div class="space-y-1.5">
              <label for="sec-room" class="block text-sm font-medium">Default Classroom</label>
              <p-select
                inputId="sec-room"
                [options]="classrooms()"
                optionLabel="name"
                optionValue="id"
                [(ngModel)]="sectionForm.defaultClassroomId"
                [showClear]="true"
                styleClass="w-full"
              />
            </div>
          </div>

          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="sec-code" class="block text-sm font-medium">Code</label>
              <input id="sec-code" type="text" pInputText [(ngModel)]="sectionForm.code" [disabled]="!!editingSectionId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="sec-strength" class="block text-sm font-medium">Max Strength</label>
              <p-inputNumber inputId="sec-strength" [(ngModel)]="sectionForm.maxStrength" [min]="1" [max]="500" styleClass="w-full" />
            </div>
          </div>

          <div class="space-y-1.5">
            <label for="sec-name" class="block text-sm font-medium">Section Name</label>
            <input id="sec-name" type="text" pInputText [(ngModel)]="sectionForm.name" class="w-full" />
          </div>

          <div class="space-y-1.5">
            <label for="sec-advisor" class="block text-sm font-medium">Class Advisor</label>
            <input id="sec-advisor" type="text" pInputText [(ngModel)]="sectionForm.classAdvisorName" class="w-full" />
          </div>

          <div class="flex items-center gap-2">
            <p-checkbox inputId="sec-active" [(ngModel)]="sectionForm.isActive" [binary]="true" />
            <label for="sec-active" class="text-sm font-medium">Section is active</label>
          </div>

          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="sectionDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveSection()" />
          </div>
        </div>
      </p-drawer>

      <app-bulk-import-dialog
        [visible]="importDialogOpen()"
        (visibleChange)="importDialogOpen.set($event)"
        title="Bulk Import Subjects"
        [columns]="['Code', 'Name', 'DepartmentCode', 'BranchCode', 'SemesterNumber', 'SubjectType', 'Credits', 'MaxMarks', 'PassingMarks', 'WeeklyHours', 'IsElective', 'IsActive']"
        sampleFileName="subjects-sample.csv"
        sampleCsvContent="Code,Name,DepartmentCode,BranchCode,SemesterNumber,SubjectType,Credits,MaxMarks,PassingMarks,WeeklyHours,IsElective,IsActive&#10;CS301,Algorithms & Data Structures,CSE,,3,Theory,4,100,40,4,false,true&#10;"
        [importHandler]="subjectImportHandler()"
        (completed)="loadSubjects()"
      />
    </div>
  `
})
export class CurriculumSectionsPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly confirm = inject(ConfirmDialogService);

  protected readonly activeTab = signal<CurriculumTab>('subjects');
  protected readonly saving = signal(false);

  protected readonly departments = signal<Department[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly classrooms = signal<Classroom[]>([]);

  protected readonly subjects = signal<Subject[]>([]);
  protected readonly subjectTotal = signal(0);
  protected readonly subjectLoading = signal(false);
  protected readonly subjectError = signal<ApiError | null>(null);
  protected readonly subjectDeptFilter = signal<string | null>(null);
  private subjectQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly sections = signal<Section[]>([]);
  protected readonly sectionTotal = signal(0);
  protected readonly sectionLoading = signal(false);
  protected readonly sectionError = signal<ApiError | null>(null);
  protected readonly sectionBranchFilter = signal<string | null>(null);
  private sectionQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly subjectDrawerOpen = signal(false);
  protected readonly editingSubjectId = signal<string | null>(null);
  protected subjectForm = {
    departmentId: '',
    branchId: null as string | null,
    semesterNumber: 1,
    code: '',
    name: '',
    subjectType: 'Theory' as SubjectType,
    credits: 4,
    maxMarks: 100,
    passingMarks: 40,
    weeklyHours: 4,
    isElective: false,
    isActive: true
  };

  protected readonly sectionDrawerOpen = signal(false);
  protected readonly editingSectionId = signal<string | null>(null);
  protected sectionForm = {
    branchId: '',
    academicYearId: '',
    semesterId: null as string | null,
    code: '',
    name: '',
    maxStrength: 60,
    classAdvisorName: '',
    defaultClassroomId: null as string | null,
    isActive: true
  };

  protected readonly importDialogOpen = signal(false);
  protected readonly subjectImportHandler = signal<(file: File) => Observable<BulkImportResult>>((f) =>
    this.adminApi.importSubjects(f)
  );

  protected readonly subjectTypes: SubjectType[] = ['Theory', 'Practical', 'Lab', 'Elective', 'Project', 'Seminar'];

  protected readonly subjectColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Subject', sortable: true },
    { field: 'semesterNumber', header: 'Sem', sortable: true },
    { field: 'subjectType', header: 'Type' },
    { field: 'credits', header: 'Credits', sortable: true },
    { field: 'maxMarks', header: 'Marks' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly sectionColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Section', sortable: true },
    { field: 'branchName', header: 'Branch & Term' },
    { field: 'maxStrength', header: 'Capacity', sortable: true },
    { field: 'classAdvisorName', header: 'Advisor' },
    { field: 'defaultClassroomName', header: 'Classroom' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  protected canManage(): boolean {
    return this.auth.hasPermission('admin.structure.manage');
  }

  protected asRecordRows<T>(items: T[]): Record<string, unknown>[] {
    return items as unknown as Record<string, unknown>[];
  }

  protected onTabChange(val: string | number | undefined): void {
    if (val) this.activeTab.set(String(val) as CurriculumTab);
  }

  onCollegeChanged(): void {
    void Promise.all([this.loadLookups(), this.loadSubjects(), this.loadSections()]);
  }

  private async loadLookups(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    try {
      const [depts, branches, years, sems, rooms] = await Promise.all([
        firstValueFrom(this.adminApi.getDepartments({ pageNumber: 1, pageSize: 100, collegeId })),
        firstValueFrom(this.adminApi.getBranches({ pageNumber: 1, pageSize: 100, collegeId })),
        firstValueFrom(this.adminApi.getAcademicYears({ pageNumber: 1, pageSize: 50, collegeId })),
        firstValueFrom(this.adminApi.getSemesters({ pageNumber: 1, pageSize: 100, collegeId })),
        firstValueFrom(this.adminApi.getClassrooms({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.departments.set(depts.items);
      this.branches.set(branches.items);
      this.academicYears.set(years.items);
      this.semesters.set(sems.items);
      this.classrooms.set(rooms.items);
    } catch {
      // Surfacing occurs on list views
    }
  }

  async loadSubjects(change?: DataTableQueryChange): Promise<void> {
    if (change) this.subjectQuery = change;
    this.subjectLoading.set(true);
    this.subjectError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getSubjects({
          ...this.subjectQuery,
          collegeId: this.context.selectedCollegeId(),
          parentId: this.subjectDeptFilter()
        })
      );
      this.subjects.set(res.items);
      this.subjectTotal.set(res.totalCount);
    } catch (err) {
      this.subjectError.set(parseApiError(err));
    } finally {
      this.subjectLoading.set(false);
    }
  }

  async loadSections(change?: DataTableQueryChange): Promise<void> {
    if (change) this.sectionQuery = change;
    this.sectionLoading.set(true);
    this.sectionError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getSections({
          ...this.sectionQuery,
          collegeId: this.context.selectedCollegeId(),
          parentId: this.sectionBranchFilter()
        })
      );
      this.sections.set(res.items);
      this.sectionTotal.set(res.totalCount);
    } catch (err) {
      this.sectionError.set(parseApiError(err));
    } finally {
      this.sectionLoading.set(false);
    }
  }

  openSubjectDrawer(item?: Subject): void {
    this.editingSubjectId.set(item?.id ?? null);
    this.subjectForm = {
      departmentId: item?.departmentId ?? this.departments()[0]?.id ?? '',
      branchId: item?.branchId ?? null,
      semesterNumber: item?.semesterNumber ?? 1,
      code: item?.code ?? '',
      name: item?.name ?? '',
      subjectType: item?.subjectType ?? 'Theory',
      credits: item?.credits ?? 4,
      maxMarks: item?.maxMarks ?? 100,
      passingMarks: item?.passingMarks ?? 40,
      weeklyHours: item?.weeklyHours ?? 4,
      isElective: item?.isElective ?? false,
      isActive: item?.isActive ?? true
    };
    this.subjectDrawerOpen.set(true);
  }

  async saveSubject(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.subjectForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingSubjectId();
      if (id) {
        await firstValueFrom(this.adminApi.updateSubject(id, payload));
        this.notifications.success('Subject updated');
      } else {
        await firstValueFrom(this.adminApi.createSubject(payload));
        this.notifications.success('Subject created');
      }
      this.subjectDrawerOpen.set(false);
      await this.loadSubjects();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteSubject(item: Subject): Promise<void> {
    const ok = await this.confirm.confirm({
      header: 'Delete Subject',
      message: `Remove subject "${item.name}"?`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteSubject(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Subject removed');
      await this.loadSubjects();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openSectionDrawer(item?: Section): void {
    this.editingSectionId.set(item?.id ?? null);
    this.sectionForm = {
      branchId: item?.branchId ?? this.branches()[0]?.id ?? '',
      academicYearId: item?.academicYearId ?? this.academicYears()[0]?.id ?? '',
      semesterId: item?.semesterId ?? null,
      code: item?.code ?? '',
      name: item?.name ?? '',
      maxStrength: item?.maxStrength ?? 60,
      classAdvisorName: item?.classAdvisorName ?? '',
      defaultClassroomId: item?.defaultClassroomId ?? null,
      isActive: item?.isActive ?? true
    };
    this.sectionDrawerOpen.set(true);
  }

  async saveSection(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.sectionForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingSectionId();
      if (id) {
        await firstValueFrom(this.adminApi.updateSection(id, payload));
        this.notifications.success('Section updated');
      } else {
        await firstValueFrom(this.adminApi.createSection(payload));
        this.notifications.success('Section created');
      }
      this.sectionDrawerOpen.set(false);
      await this.loadSections();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteSection(item: Section): Promise<void> {
    const ok = await this.confirm.confirm({
      header: 'Delete Section',
      message: `Remove section "${item.name}"?`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteSection(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Section removed');
      await this.loadSections();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openImportSubjects(): void {
    const collegeId = this.context.selectedCollegeId();
    this.subjectImportHandler.set((f) => this.adminApi.importSubjects(f, collegeId));
    this.importDialogOpen.set(true);
  }

  async exportSubjects(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.adminApi.exportSubjects({
          ...this.subjectQuery,
          collegeId: this.context.selectedCollegeId(),
          parentId: this.subjectDeptFilter()
        })
      );
      this.adminApi.downloadBlob(blob, 'subjects.xlsx');
    } catch (err) {
      this.notifications.error('Export failed', parseApiError(err).detail);
    }
  }

  async exportSections(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.adminApi.exportSections({
          ...this.sectionQuery,
          collegeId: this.context.selectedCollegeId(),
          parentId: this.sectionBranchFilter()
        })
      );
      this.adminApi.downloadBlob(blob, 'sections.xlsx');
    } catch (err) {
      this.notifications.error('Export failed', parseApiError(err).detail);
    }
  }
}
