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
import { TextareaModule } from 'primeng/textarea';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import {
  AcademicProgram,
  Branch,
  BulkImportResult,
  Course,
  CourseDeliveryMode,
  DegreeLevel,
  Department
} from '@core/admin/admin.models';
import { Campus } from '@core/saas/saas.models';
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

type StructureTab = 'departments' | 'programs' | 'courses' | 'branches';

@Component({
  selector: 'app-academic-structure-page',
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
    TextareaModule,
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
        title="Academic Structure Management"
        subtitle="Manage college departments, degree programs, courses, and specialized branches."
      />

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
          <p-tab value="departments">Departments</p-tab>
          <p-tab value="programs">Programs</p-tab>
          <p-tab value="courses">Courses</p-tab>
          <p-tab value="branches">Branches</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- Departments -->
          <p-tabpanel value="departments">
            <div class="pt-4 space-y-4">
              <app-data-table
                title="Departments"
                subtitle="Academic & administrative departments"
                [columns]="departmentColumns"
                [rows]="asRecordRows(departments())"
                [totalRecords]="deptTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="deptLoading()"
                [error]="deptError()"
                searchPlaceholder="Search departments..."
                (queryChange)="loadDepartments($event)"
                (retry)="loadDepartments()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportCurrent('departments')"
                   />
                  @if (canManage()) {
                    <p-button
                      label="Import CSV"
                      icon="pi pi-upload"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      (onClick)="openImport('departments')"
                     />
                    <p-button
                      label="New Department"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openDepartmentDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.campusName || 'All Campuses' }}</td>
                  <td>{{ row.headOfDepartmentName || '—' }}</td>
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
                          (onClick)="openDepartmentDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteEntity('departments', row.id, row.name)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Programs -->
          <p-tabpanel value="programs">
            <div class="pt-4 space-y-4">
              <app-data-table
                title="Academic Programs"
                subtitle="Degree programs mapped to departments"
                [columns]="programColumns"
                [rows]="asRecordRows(programs())"
                [totalRecords]="progTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="progLoading()"
                [error]="progError()"
                searchPlaceholder="Search programs..."
                (queryChange)="loadPrograms($event)"
                (retry)="loadPrograms()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportCurrent('programs')"
                   />
                  @if (canManage()) {
                    <p-button
                      label="Import CSV"
                      icon="pi pi-upload"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      (onClick)="openImport('programs')"
                     />
                    <p-button
                      label="New Program"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openProgramDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.departmentName }}</td>
                  <td><app-status-badge [label]="row.degreeLevel" tone="info" /></td>
                  <td>{{ row.durationYears }}y / {{ row.totalSemesters }} sem</td>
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
                          (onClick)="openProgramDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteEntity('programs', row.id, row.name)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Courses -->
          <p-tabpanel value="courses">
            <div class="pt-4 space-y-4">
              <app-data-table
                title="Courses"
                subtitle="Courses offered under academic programs"
                [columns]="courseColumns"
                [rows]="asRecordRows(courses())"
                [totalRecords]="courseTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="courseLoading()"
                [error]="courseError()"
                searchPlaceholder="Search courses..."
                (queryChange)="loadCourses($event)"
                (retry)="loadCourses()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportCurrent('courses')"
                   />
                  @if (canManage()) {
                    <p-button
                      label="Import CSV"
                      icon="pi pi-upload"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      (onClick)="openImport('courses')"
                     />
                    <p-button
                      label="New Course"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openCourseDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.programName }}</td>
                  <td><app-status-badge [label]="row.deliveryMode" tone="info" /></td>
                  <td>{{ row.intakeCapacity }}</td>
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
                          (onClick)="openCourseDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteEntity('courses', row.id, row.name)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Branches -->
          <p-tabpanel value="branches">
            <div class="pt-4 space-y-4">
              <app-data-table
                title="Branches / Specializations"
                subtitle="Stream specializations linked to courses & departments"
                [columns]="branchColumns"
                [rows]="asRecordRows(branches())"
                [totalRecords]="branchTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="branchLoading()"
                [error]="branchError()"
                searchPlaceholder="Search branches..."
                (queryChange)="loadBranches($event)"
                (retry)="loadBranches()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportCurrent('branches')"
                   />
                  @if (canManage()) {
                    <p-button
                      label="Import CSV"
                      icon="pi pi-upload"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      (onClick)="openImport('branches')"
                     />
                    <p-button
                      label="New Branch"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openBranchDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.courseName }}</td>
                  <td>{{ row.departmentName || '—' }}</td>
                  <td>{{ row.intakeCapacity }}</td>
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
                          (onClick)="openBranchDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteEntity('branches', row.id, row.name)"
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

      <!-- Department Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="deptDrawerOpen()"
        (visibleChange)="deptDrawerOpen.set($event)"
        position="right"
        [header]="editingDeptId() ? 'Edit Department' : 'Create Department'"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="dept-campus" class="block text-sm font-medium">Campus (optional)</label>
            <p-select
              inputId="dept-campus"
              [options]="campuses()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="deptForm.campusId"
              [showClear]="true"
              placeholder="All Campuses"
              styleClass="w-full"
            />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="dept-code" class="block text-sm font-medium">Code *</label>
              <input
                id="dept-code"
                type="text"
                pInputText
                [(ngModel)]="deptForm.code"
                [disabled]="!!editingDeptId()"
                maxlength="24"
                placeholder="CSE"
                class="w-full uppercase font-mono-code"
              />
              <small class="block text-xs text-[var(--text-muted)]">2–24 chars, no spaces (e.g. CSE)</small>
            </div>
            <div class="space-y-1.5">
              <label for="dept-short" class="block text-sm font-medium">Short Name</label>
              <input id="dept-short" type="text" pInputText [(ngModel)]="deptForm.shortName" placeholder="CSE" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="dept-name" class="block text-sm font-medium">Department Name *</label>
            <input
              id="dept-name"
              type="text"
              pInputText
              [(ngModel)]="deptForm.name"
              placeholder="e.g. Computer Science and Engineering"
              class="w-full"
            />
          </div>
          <div class="space-y-1.5">
            <label for="dept-hod" class="block text-sm font-medium">Head of Department</label>
            <input id="dept-hod" type="text" pInputText [(ngModel)]="deptForm.headOfDepartmentName" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="dept-email" class="block text-sm font-medium">Email</label>
              <input id="dept-email" type="email" pInputText [(ngModel)]="deptForm.email" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="dept-phone" class="block text-sm font-medium">Phone</label>
              <input id="dept-phone" type="text" pInputText [(ngModel)]="deptForm.phoneNumber" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="dept-desc" class="block text-sm font-medium">Description</label>
            <textarea id="dept-desc" pTextarea rows="3" [(ngModel)]="deptForm.description" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2 pt-1">
            <p-checkbox inputId="dept-active" [(ngModel)]="deptForm.isActive" [binary]="true" />
            <label for="dept-active" class="text-sm font-medium">Department is active</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="deptDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveDepartment()" />
          </div>
        </div>
      </p-drawer>

      <!-- Program Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="progDrawerOpen()"
        (visibleChange)="progDrawerOpen.set($event)"
        position="right"
        [header]="editingProgId() ? 'Edit Program' : 'Create Program'"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="prog-dept" class="block text-sm font-medium">Department</label>
            <p-select
              inputId="prog-dept"
              [options]="allDepartments()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="progForm.departmentId"
              placeholder="Select department"
              styleClass="w-full"
            />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="prog-code" class="block text-sm font-medium">Code</label>
              <input id="prog-code" type="text" pInputText [(ngModel)]="progForm.code" [disabled]="!!editingProgId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="prog-degree" class="block text-sm font-medium">Degree Level</label>
              <p-select inputId="prog-degree" [options]="degreeLevels" [(ngModel)]="progForm.degreeLevel" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="prog-name" class="block text-sm font-medium">Program Name</label>
            <input id="prog-name" type="text" pInputText [(ngModel)]="progForm.name" class="w-full" />
          </div>
          <div class="grid grid-cols-3 gap-3">
            <div class="space-y-1.5">
              <label for="prog-years" class="block text-sm font-medium">Years</label>
              <p-inputNumber inputId="prog-years" [(ngModel)]="progForm.durationYears" [min]="1" [max]="10" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="prog-semesters" class="block text-sm font-medium">Semesters</label>
              <p-inputNumber inputId="prog-semesters" [(ngModel)]="progForm.totalSemesters" [min]="1" [max]="20" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="prog-credits" class="block text-sm font-medium">Credits</label>
              <p-inputNumber inputId="prog-credits" [(ngModel)]="progForm.totalCredits" [min]="0" [max]="600" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="prog-desc" class="block text-sm font-medium">Description</label>
            <textarea id="prog-desc" pTextarea rows="2" [(ngModel)]="progForm.description" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="prog-active" [(ngModel)]="progForm.isActive" [binary]="true" />
            <label for="prog-active" class="text-sm font-medium">Program is active</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="progDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveProgram()" />
          </div>
        </div>
      </p-drawer>

      <!-- Course Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="courseDrawerOpen()"
        (visibleChange)="courseDrawerOpen.set($event)"
        position="right"
        [header]="editingCourseId() ? 'Edit Course' : 'Create Course'"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="course-program" class="block text-sm font-medium">Program</label>
            <p-select
              inputId="course-program"
              [options]="allPrograms()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="courseForm.programId"
              placeholder="Select program"
              styleClass="w-full"
            />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="course-code" class="block text-sm font-medium">Code</label>
              <input id="course-code" type="text" pInputText [(ngModel)]="courseForm.code" [disabled]="!!editingCourseId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="course-mode" class="block text-sm font-medium">Delivery Mode</label>
              <p-select inputId="course-mode" [options]="deliveryModes" [(ngModel)]="courseForm.deliveryMode" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="course-name" class="block text-sm font-medium">Course Name</label>
            <input id="course-name" type="text" pInputText [(ngModel)]="courseForm.name" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="course-intake" class="block text-sm font-medium">Intake Capacity</label>
            <p-inputNumber inputId="course-intake" [(ngModel)]="courseForm.intakeCapacity" [min]="1" [max]="5000" styleClass="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="course-desc" class="block text-sm font-medium">Description</label>
            <textarea id="course-desc" pTextarea rows="2" [(ngModel)]="courseForm.description" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="course-active" [(ngModel)]="courseForm.isActive" [binary]="true" />
            <label for="course-active" class="text-sm font-medium">Course is active</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="courseDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveCourse()" />
          </div>
        </div>
      </p-drawer>

      <!-- Branch Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="branchDrawerOpen()"
        (visibleChange)="branchDrawerOpen.set($event)"
        position="right"
        [header]="editingBranchId() ? 'Edit Branch' : 'Create Branch'"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="branch-course" class="block text-sm font-medium">Course</label>
            <p-select
              inputId="branch-course"
              [options]="allCourses()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="branchForm.courseId"
              placeholder="Select course"
              styleClass="w-full"
            />
          </div>
          <div class="space-y-1.5">
            <label for="branch-dept" class="block text-sm font-medium">Host Department (optional)</label>
            <p-select
              inputId="branch-dept"
              [options]="allDepartments()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="branchForm.departmentId"
              [showClear]="true"
              styleClass="w-full"
            />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="branch-code" class="block text-sm font-medium">Code</label>
              <input id="branch-code" type="text" pInputText [(ngModel)]="branchForm.code" [disabled]="!!editingBranchId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="branch-intake" class="block text-sm font-medium">Intake Capacity</label>
              <p-inputNumber inputId="branch-intake" [(ngModel)]="branchForm.intakeCapacity" [min]="1" [max]="2000" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="branch-name" class="block text-sm font-medium">Branch Name</label>
            <input id="branch-name" type="text" pInputText [(ngModel)]="branchForm.name" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="branch-spec" class="block text-sm font-medium">Specialization Area</label>
            <input id="branch-spec" type="text" pInputText [(ngModel)]="branchForm.specializationArea" class="w-full" />
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="branch-active" [(ngModel)]="branchForm.isActive" [binary]="true" />
            <label for="branch-active" class="text-sm font-medium">Branch is active</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="branchDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveBranch()" />
          </div>
        </div>
      </p-drawer>

      <!-- Reusable CSV Import Dialog -->
      <app-bulk-import-dialog
        [visible]="importDialogOpen()"
        (visibleChange)="importDialogOpen.set($event)"
        [title]="importTitle()"
        [columns]="importColumns()"
        [sampleFileName]="importSampleFile()"
        [sampleCsvContent]="importSampleCsv()"
        [importHandler]="importHandler()"
        (completed)="onImportCompleted()"
      />
    </div>
  `
})
export class AcademicStructurePage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly confirm = inject(ConfirmDialogService);

  protected readonly activeTab = signal<StructureTab>('departments');
  protected readonly saving = signal(false);

  protected readonly campuses = signal<Campus[]>([]);
  protected readonly allDepartments = signal<Department[]>([]);
  protected readonly allPrograms = signal<AcademicProgram[]>([]);
  protected readonly allCourses = signal<Course[]>([]);

  protected readonly departments = signal<Department[]>([]);
  protected readonly deptTotal = signal(0);
  protected readonly deptLoading = signal(false);
  protected readonly deptError = signal<ApiError | null>(null);
  private deptQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly programs = signal<AcademicProgram[]>([]);
  protected readonly progTotal = signal(0);
  protected readonly progLoading = signal(false);
  protected readonly progError = signal<ApiError | null>(null);
  private progQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly courses = signal<Course[]>([]);
  protected readonly courseTotal = signal(0);
  protected readonly courseLoading = signal(false);
  protected readonly courseError = signal<ApiError | null>(null);
  private courseQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly branches = signal<Branch[]>([]);
  protected readonly branchTotal = signal(0);
  protected readonly branchLoading = signal(false);
  protected readonly branchError = signal<ApiError | null>(null);
  private branchQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  // Drawers
  protected readonly deptDrawerOpen = signal(false);
  protected readonly editingDeptId = signal<string | null>(null);
  protected deptForm = {
    campusId: null as string | null,
    code: '',
    name: '',
    shortName: '',
    headOfDepartmentName: '',
    email: '',
    phoneNumber: '',
    description: '',
    isActive: true
  };

  protected readonly progDrawerOpen = signal(false);
  protected readonly editingProgId = signal<string | null>(null);
  protected progForm = {
    departmentId: '',
    code: '',
    name: '',
    degreeLevel: 'Undergraduate' as DegreeLevel,
    durationYears: 4,
    totalSemesters: 8,
    totalCredits: 160,
    description: '',
    isActive: true
  };

  protected readonly courseDrawerOpen = signal(false);
  protected readonly editingCourseId = signal<string | null>(null);
  protected courseForm = {
    programId: '',
    code: '',
    name: '',
    deliveryMode: 'FullTime' as CourseDeliveryMode,
    intakeCapacity: 60,
    description: '',
    isActive: true
  };

  protected readonly branchDrawerOpen = signal(false);
  protected readonly editingBranchId = signal<string | null>(null);
  protected branchForm = {
    courseId: '',
    departmentId: null as string | null,
    code: '',
    name: '',
    specializationArea: '',
    intakeCapacity: 60,
    isActive: true
  };

  // CSV import
  protected readonly importDialogOpen = signal(false);
  protected readonly importTitle = signal('Bulk Import');
  protected readonly importColumns = signal<string[]>([]);
  protected readonly importSampleFile = signal('sample.csv');
  protected readonly importSampleCsv = signal('');
  protected readonly importHandler = signal<(file: File) => Observable<BulkImportResult>>((file) =>
    this.adminApi.importDepartments(file)
  );

  protected readonly degreeLevels: DegreeLevel[] = [
    'Diploma',
    'Undergraduate',
    'Postgraduate',
    'Doctorate',
    'Certificate'
  ];
  protected readonly deliveryModes: CourseDeliveryMode[] = ['FullTime', 'PartTime', 'Online', 'Hybrid'];

  protected readonly departmentColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Department', sortable: true },
    { field: 'campusName', header: 'Campus' },
    { field: 'headOfDepartmentName', header: 'HOD' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly programColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Program', sortable: true },
    { field: 'departmentName', header: 'Department' },
    { field: 'degreeLevel', header: 'Level', sortable: true },
    { field: 'durationYears', header: 'Duration' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly courseColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Course', sortable: true },
    { field: 'programName', header: 'Program' },
    { field: 'deliveryMode', header: 'Delivery' },
    { field: 'intakeCapacity', header: 'Intake', sortable: true },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly branchColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Branch', sortable: true },
    { field: 'courseName', header: 'Course' },
    { field: 'departmentName', header: 'Department' },
    { field: 'intakeCapacity', header: 'Intake', sortable: true },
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

  protected onTabChange(value: string | number | undefined): void {
    if (value) {
      this.activeTab.set(String(value) as StructureTab);
    }
  }

  onCollegeChanged(): void {
    void Promise.all([
      this.loadLookups(),
      this.loadDepartments(),
      this.loadPrograms(),
      this.loadCourses(),
      this.loadBranches()
    ]);
  }

  private async loadLookups(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    try {
      const [campusList, deptList, progList, courseList] = await Promise.all([
        firstValueFrom(this.adminApi.getCampuses(collegeId)),
        firstValueFrom(this.adminApi.getDepartments({ pageNumber: 1, pageSize: 100, collegeId })),
        firstValueFrom(this.adminApi.getPrograms({ pageNumber: 1, pageSize: 100, collegeId })),
        firstValueFrom(this.adminApi.getCourses({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.campuses.set(campusList);
      this.allDepartments.set(deptList.items);
      this.allPrograms.set(progList.items);
      this.allCourses.set(courseList.items);
    } catch {
      // Errors surfaced by primary grids
    }
  }

  async loadDepartments(change?: DataTableQueryChange): Promise<void> {
    if (change) this.deptQuery = change;
    this.deptLoading.set(true);
    this.deptError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getDepartments({ ...this.deptQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.departments.set(res.items);
      this.deptTotal.set(res.totalCount);
    } catch (err) {
      this.deptError.set(parseApiError(err));
    } finally {
      this.deptLoading.set(false);
    }
  }

  async loadPrograms(change?: DataTableQueryChange): Promise<void> {
    if (change) this.progQuery = change;
    this.progLoading.set(true);
    this.progError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getPrograms({ ...this.progQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.programs.set(res.items);
      this.progTotal.set(res.totalCount);
    } catch (err) {
      this.progError.set(parseApiError(err));
    } finally {
      this.progLoading.set(false);
    }
  }

  async loadCourses(change?: DataTableQueryChange): Promise<void> {
    if (change) this.courseQuery = change;
    this.courseLoading.set(true);
    this.courseError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getCourses({ ...this.courseQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.courses.set(res.items);
      this.courseTotal.set(res.totalCount);
    } catch (err) {
      this.courseError.set(parseApiError(err));
    } finally {
      this.courseLoading.set(false);
    }
  }

  async loadBranches(change?: DataTableQueryChange): Promise<void> {
    if (change) this.branchQuery = change;
    this.branchLoading.set(true);
    this.branchError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getBranches({ ...this.branchQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.branches.set(res.items);
      this.branchTotal.set(res.totalCount);
    } catch (err) {
      this.branchError.set(parseApiError(err));
    } finally {
      this.branchLoading.set(false);
    }
  }

  openDepartmentDrawer(item?: Department): void {
    this.editingDeptId.set(item?.id ?? null);
    this.deptForm = {
      campusId: item?.campusId ?? null,
      code: item?.code ?? '',
      name: item?.name ?? '',
      shortName: item?.shortName ?? '',
      headOfDepartmentName: item?.headOfDepartmentName ?? '',
      email: item?.email ?? '',
      phoneNumber: item?.phoneNumber ?? '',
      description: item?.description ?? '',
      isActive: item?.isActive ?? true
    };
    this.deptDrawerOpen.set(true);
  }

  async saveDepartment(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.deptForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingDeptId();
      if (id) {
        await firstValueFrom(this.adminApi.updateDepartment(id, payload));
        this.notifications.success('Department updated');
      } else {
        await firstValueFrom(this.adminApi.createDepartment(payload));
        this.notifications.success('Department created');
      }
      this.deptDrawerOpen.set(false);
      await Promise.all([this.loadLookups(), this.loadDepartments()]);
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  openProgramDrawer(item?: AcademicProgram): void {
    this.editingProgId.set(item?.id ?? null);
    this.progForm = {
      departmentId: item?.departmentId ?? this.allDepartments()[0]?.id ?? '',
      code: item?.code ?? '',
      name: item?.name ?? '',
      degreeLevel: item?.degreeLevel ?? 'Undergraduate',
      durationYears: item?.durationYears ?? 4,
      totalSemesters: item?.totalSemesters ?? 8,
      totalCredits: item?.totalCredits ?? 160,
      description: item?.description ?? '',
      isActive: item?.isActive ?? true
    };
    this.progDrawerOpen.set(true);
  }

  async saveProgram(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.progForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingProgId();
      if (id) {
        await firstValueFrom(this.adminApi.updateProgram(id, payload));
        this.notifications.success('Program updated');
      } else {
        await firstValueFrom(this.adminApi.createProgram(payload));
        this.notifications.success('Program created');
      }
      this.progDrawerOpen.set(false);
      await Promise.all([this.loadLookups(), this.loadPrograms()]);
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  openCourseDrawer(item?: Course): void {
    this.editingCourseId.set(item?.id ?? null);
    this.courseForm = {
      programId: item?.programId ?? this.allPrograms()[0]?.id ?? '',
      code: item?.code ?? '',
      name: item?.name ?? '',
      deliveryMode: item?.deliveryMode ?? 'FullTime',
      intakeCapacity: item?.intakeCapacity ?? 60,
      description: item?.description ?? '',
      isActive: item?.isActive ?? true
    };
    this.courseDrawerOpen.set(true);
  }

  async saveCourse(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.courseForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingCourseId();
      if (id) {
        await firstValueFrom(this.adminApi.updateCourse(id, payload));
        this.notifications.success('Course updated');
      } else {
        await firstValueFrom(this.adminApi.createCourse(payload));
        this.notifications.success('Course created');
      }
      this.courseDrawerOpen.set(false);
      await Promise.all([this.loadLookups(), this.loadCourses()]);
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  openBranchDrawer(item?: Branch): void {
    this.editingBranchId.set(item?.id ?? null);
    this.branchForm = {
      courseId: item?.courseId ?? this.allCourses()[0]?.id ?? '',
      departmentId: item?.departmentId ?? null,
      code: item?.code ?? '',
      name: item?.name ?? '',
      specializationArea: item?.specializationArea ?? '',
      intakeCapacity: item?.intakeCapacity ?? 60,
      isActive: item?.isActive ?? true
    };
    this.branchDrawerOpen.set(true);
  }

  async saveBranch(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.branchForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingBranchId();
      if (id) {
        await firstValueFrom(this.adminApi.updateBranch(id, payload));
        this.notifications.success('Branch updated');
      } else {
        await firstValueFrom(this.adminApi.createBranch(payload));
        this.notifications.success('Branch created');
      }
      this.branchDrawerOpen.set(false);
      await this.loadBranches();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteEntity(tab: StructureTab, id: string, label: string): Promise<void> {
    const ok = await this.confirm.confirm({
      header: 'Confirm Removal',
      message: `Remove "${label}"? Linked child records must be reassigned or removed first.`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;

    const collegeId = this.context.selectedCollegeId();
    try {
      if (tab === 'departments') {
        await firstValueFrom(this.adminApi.deleteDepartment(id, collegeId));
        await Promise.all([this.loadLookups(), this.loadDepartments()]);
      } else if (tab === 'programs') {
        await firstValueFrom(this.adminApi.deleteProgram(id, collegeId));
        await Promise.all([this.loadLookups(), this.loadPrograms()]);
      } else if (tab === 'courses') {
        await firstValueFrom(this.adminApi.deleteCourse(id, collegeId));
        await Promise.all([this.loadLookups(), this.loadCourses()]);
      } else {
        await firstValueFrom(this.adminApi.deleteBranch(id, collegeId));
        await this.loadBranches();
      }
      this.notifications.success('Record removed');
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  async exportCurrent(tab: StructureTab): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    try {
      if (tab === 'departments') {
        const blob = await firstValueFrom(this.adminApi.exportDepartments({ ...this.deptQuery, collegeId }));
        this.adminApi.downloadBlob(blob, 'departments.xlsx');
      } else if (tab === 'programs') {
        const blob = await firstValueFrom(this.adminApi.exportPrograms({ ...this.progQuery, collegeId }));
        this.adminApi.downloadBlob(blob, 'programs.xlsx');
      } else if (tab === 'courses') {
        const blob = await firstValueFrom(this.adminApi.exportCourses({ ...this.courseQuery, collegeId }));
        this.adminApi.downloadBlob(blob, 'courses.xlsx');
      } else {
        const blob = await firstValueFrom(this.adminApi.exportBranches({ ...this.branchQuery, collegeId }));
        this.adminApi.downloadBlob(blob, 'branches.xlsx');
      }
    } catch (err) {
      this.notifications.error('Export failed', parseApiError(err).detail);
    }
  }

  openImport(tab: StructureTab): void {
    const collegeId = this.context.selectedCollegeId();
    if (tab === 'departments') {
      this.importTitle.set('Bulk Import Departments');
      this.importColumns.set(['Code', 'Name', 'ShortName', 'HeadOfDepartment', 'Email', 'PhoneNumber', 'CampusCode', 'IsActive']);
      this.importSampleFile.set('departments-sample.csv');
      this.importSampleCsv.set(
        'Code,Name,ShortName,HeadOfDepartment,Email,PhoneNumber,CampusCode,IsActive\nCSE,Computer Science & Engineering,CS,Dr. Alan Turing,cse@college.edu,+1-555-0101,,true\n'
      );
      this.importHandler.set((f) => this.adminApi.importDepartments(f, collegeId));
    } else if (tab === 'programs') {
      this.importTitle.set('Bulk Import Programs');
      this.importColumns.set(['Code', 'Name', 'DepartmentCode', 'DegreeLevel', 'DurationYears', 'TotalSemesters', 'TotalCredits', 'IsActive']);
      this.importSampleFile.set('programs-sample.csv');
      this.importSampleCsv.set(
        'Code,Name,DepartmentCode,DegreeLevel,DurationYears,TotalSemesters,TotalCredits,IsActive\nBTECH,Bachelor of Technology,CSE,Undergraduate,4,8,160,true\n'
      );
      this.importHandler.set((f) => this.adminApi.importPrograms(f, collegeId));
    } else if (tab === 'courses') {
      this.importTitle.set('Bulk Import Courses');
      this.importColumns.set(['Code', 'Name', 'ProgramCode', 'DeliveryMode', 'IntakeCapacity', 'IsActive']);
      this.importSampleFile.set('courses-sample.csv');
      this.importSampleCsv.set(
        'Code,Name,ProgramCode,DeliveryMode,IntakeCapacity,IsActive\nBTECH-CS,B.Tech Computer Science,BTECH,FullTime,180,true\n'
      );
      this.importHandler.set((f) => this.adminApi.importCourses(f, collegeId));
    } else {
      this.importTitle.set('Bulk Import Branches');
      this.importColumns.set(['Code', 'Name', 'CourseCode', 'DepartmentCode', 'SpecializationArea', 'IntakeCapacity', 'IsActive']);
      this.importSampleFile.set('branches-sample.csv');
      this.importSampleCsv.set(
        'Code,Name,CourseCode,DepartmentCode,SpecializationArea,IntakeCapacity,IsActive\nCS-AI,Artificial Intelligence & ML,BTECH-CS,CSE,Machine Learning,60,true\n'
      );
      this.importHandler.set((f) => this.adminApi.importBranches(f, collegeId));
    }
    this.importDialogOpen.set(true);
  }

  onImportCompleted(): void {
    this.onCollegeChanged();
  }
}
