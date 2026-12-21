import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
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
import { AuthService } from '@core/auth/auth.service';
import { HrPlacementApiService } from '@core/hr-placement/hr-placement-api.service';
import {
  HrAttendanceRecordDto,
  HrAttendanceStatus,
  HrDepartmentSummaryDto,
  HrDesignationDto,
  HrEmployeeDocumentDto,
  HrEmployeeDto,
  HrEmploymentStatus,
  HrEmploymentType,
  HrExitRequestDto,
  HrExitStatus,
  HrExitType,
  HrLeavePolicyDto,
  HrLeaveRequestDto,
  HrLeaveRequestStatus,
  HrReportDto
} from '@core/hr-placement/hr-placement.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-hr-workspace-page',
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
    MetricCardComponent,
    StatusBadgeComponent,
    BarChartComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="HR & Workforce Management"
        title="Employees, Onboarding, Leave Approvals & Exits"
        subtitle="Manage employee onboarding, designations, attendance logs, multi-step leave workflows, verified employee document vaults, and full-and-final exit clearances."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canReadStaff()) {
            <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportExcel()" />
          }
          @if (canManage()) {
            <p-button label="New Designation" icon="pi pi-id-card" severity="secondary" [outlined]="true" size="small" (onClick)="openDesignationDialog()" />
            <p-button label="Onboard Employee" icon="pi pi-user-plus" size="small" (onClick)="openOnboardDialog()" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !report() && leaveRequests().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (report(); as rep) {
          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <app-metric-card
              label="Total Workforce"
              [value]="rep.activeEmployees + ' / ' + rep.totalEmployees"
              [hint]="rep.onboardingEmployees + ' onboarding · ' + rep.onNoticeOrExited + ' notice/exited'"
              icon="pi pi-users"
            />
            <app-metric-card
              label="Pending Leave Requests"
              [value]="'' + rep.pendingLeaveRequests"
              [hint]="leavePolicies().length + ' configured leave policies'"
              icon="pi pi-calendar-minus"
            />
            <app-metric-card
              label="Open Exit Clearances"
              [value]="'' + rep.openExitRequests"
              [hint]="rep.pendingReimbursements + ' pending expense claims'"
              icon="pi pi-sign-out"
            />
            <app-metric-card
              label="Latest Payroll Run"
              [value]="'' + rep.monthlyPayrollRunTotal"
              [hint]="rep.collegeName"
              icon="pi pi-wallet"
            />
          </div>

          @if (departmentBars().length > 0) {
            <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
              <h2 class="text-sm font-semibold m-0">Active Staff by Department</h2>
              <app-bar-chart [data]="departmentBars()" ariaLabel="Active HR staff by department" />
            </section>
          }
        }

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs">
          <p-tabs value="0">
            <p-tablist>
              @if (canReadStaff()) {
                <p-tab value="0">Employees &amp; Docs ({{ employees().length }})</p-tab>
                <p-tab value="1">Designations ({{ designations().length }})</p-tab>
              }
              <p-tab [value]="canReadStaff() ? '2' : '0'">Attendance ({{ attendance().length }})</p-tab>
              <p-tab [value]="canReadStaff() ? '3' : '1'">Leaves &amp; Policies ({{ leaveRequests().length }})</p-tab>
              <p-tab [value]="canReadStaff() ? '4' : '2'">Exit Management ({{ exitRequests().length }})</p-tab>
            </p-tablist>

            <p-tabpanels>
              @if (canReadStaff()) {
                <p-tabpanel value="0">
                  <div class="space-y-4 pt-4">
                    <div class="flex flex-wrap items-end gap-2">
                      <div class="flex-1 min-w-[220px]">
                        <label for="hrEmpSearch" class="block text-xs font-medium text-[var(--text-muted)] mb-1">Search Employee Code, Name, or Email</label>
                        <input id="hrEmpSearch" pInputText class="w-full" [(ngModel)]="searchTerm" placeholder="e.g. EMP-001 or Jane" (keyup.enter)="loadEmployees()" />
                      </div>
                      <p-button label="Search" icon="pi pi-search" size="small" (onClick)="loadEmployees()" />
                    </div>

                    @if (employees().length === 0) {
                      <app-empty-state title="No employees onboarded" description="Onboard faculty or staff members to manage attendance, leave balances, documents, and payroll." />
                    } @else {
                      <div class="overflow-x-auto">
                        <table class="w-full text-sm text-left border-collapse">
                          <thead>
                            <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                              <th class="py-2 pr-4">Employee</th>
                              <th class="py-2 pr-4">Department / Designation</th>
                              <th class="py-2 pr-4">Joined &amp; Type</th>
                              <th class="py-2 pr-4 text-right">Base Monthly</th>
                              <th class="py-2 pr-4">Status</th>
                              <th class="py-2 text-right">Documents</th>
                            </tr>
                          </thead>
                          <tbody class="divide-y divide-[var(--border-subtle)]">
                            @for (emp of employees(); track emp.id) {
                              <tr>
                                <td class="py-3 pr-4">
                                  <div class="font-medium">{{ emp.fullName }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ emp.employeeCode }})</span></div>
                                  <div class="text-xs text-[var(--text-muted)]">{{ emp.email }} &bull; {{ emp.phoneNumber }}</div>
                                </td>
                                <td class="py-3 pr-4 text-xs">{{ emp.departmentName || 'Unassigned' }} &bull; {{ emp.designationTitle || 'No Title' }}</td>
                                <td class="py-3 pr-4 text-xs">{{ emp.dateOfJoining }} &bull; {{ emp.employmentType }}</td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ emp.baseMonthlySalary }} {{ emp.currencyCode }}</td>
                                <td class="py-3 pr-4">
                                  <app-status-badge [label]="emp.status" [tone]="employmentTone(emp.status)" />
                                </td>
                                <td class="py-3 text-right">
                                  <p-button label="Documents" icon="pi pi-folder-open" size="small" severity="secondary" [outlined]="true" (onClick)="openDocumentsDialog(emp)" />
                                </td>
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    }
                  </div>
                </p-tabpanel>

                <p-tabpanel value="1">
                  <div class="space-y-4 pt-4">
                    @if (designations().length === 0) {
                      <app-empty-state title="No designations configured" description="Add job grades and salary bands before onboarding employees." />
                    } @else {
                      <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                        @for (d of designations(); track d.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-1.5">
                            <div class="flex items-center justify-between">
                              <span class="font-semibold">{{ d.title }}</span>
                              <app-status-badge [label]="d.gradeLevel" tone="info" />
                            </div>
                            <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ d.code }}</div>
                            <div class="text-xs text-[var(--text-muted)]">Band: {{ d.minMonthlySalary }} &ndash; {{ d.maxMonthlySalary }} / month</div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </p-tabpanel>
              }

              <p-tabpanel [value]="canReadStaff() ? '2' : '0'">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    @if (canManage()) {
                      <p-button label="Log Attendance" icon="pi pi-clock" size="small" (onClick)="openAttendanceDialog()" />
                    }
                  </div>
                  @if (attendance().length === 0) {
                    <app-empty-state title="No attendance records" description="Record daily present, work-from-home, or unpaid absent entries used during payroll calculation." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Date</th>
                            <th class="py-2 pr-4">Employee</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 pr-4 text-right">Worked Hrs</th>
                            <th class="py-2">Remarks</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (a of attendance(); track a.id) {
                            <tr>
                              <td class="py-2.5 pr-4 font-mono-code text-xs">{{ a.attendanceDate }}</td>
                              <td class="py-2.5 pr-4 font-medium">{{ a.employeeName }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ a.employeeCode }})</span></td>
                              <td class="py-2.5 pr-4"><app-status-badge [label]="a.status" [tone]="attendanceTone(a.status)" /></td>
                              <td class="py-2.5 pr-4 text-right font-mono-code">{{ a.workedHours }}h (+{{ a.overtimeHours }}h OT)</td>
                              <td class="py-2.5 text-xs text-[var(--text-muted)]">{{ a.remarks || '-' }}</td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel [value]="canReadStaff() ? '3' : '1'">
                <div class="space-y-6 pt-4">
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <h3 class="text-sm font-semibold m-0">Leave Policies ({{ leavePolicies().length }})</h3>
                    <div class="flex gap-2">
                      @if (canManage()) {
                        <p-button label="New Policy" icon="pi pi-plus" severity="secondary" [outlined]="true" size="small" (onClick)="openPolicyDialog()" />
                      }
                      <p-button label="Apply Leave" icon="pi pi-calendar-plus" size="small" (onClick)="openLeaveDialog()" />
                    </div>
                  </div>

                  @if (leavePolicies().length > 0) {
                    <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
                      @for (p of leavePolicies(); track p.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-1">
                          <div class="font-semibold text-sm">{{ p.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ p.code }})</span></div>
                          <div>{{ p.annualAllocationDays }} days/yr &bull; Carry forward {{ p.maxCarryForwardDays }}d &bull; {{ p.requiredApprovalSteps }}-step approval</div>
                        </div>
                      }
                    </div>
                  }

                  @if (leaveRequests().length === 0) {
                    <app-empty-state title="No leave requests" description="Leave applications and multi-step approval workflows appear here." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Request #</th>
                            <th class="py-2 pr-4">Employee &amp; Policy</th>
                            <th class="py-2 pr-4">Dates</th>
                            <th class="py-2 pr-4">Approval Progress</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (lr of leaveRequests(); track lr.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ lr.requestNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ lr.employeeName }}</div>
                                <div class="text-xs text-[var(--text-muted)]">{{ lr.leavePolicyName }} &bull; {{ lr.reason }}</div>
                              </td>
                              <td class="py-3 pr-4 text-xs">{{ lr.fromDate }} &ndash; {{ lr.toDate }} ({{ lr.totalDays }}d)</td>
                              <td class="py-3 pr-4">
                                <app-status-badge [label]="lr.status + ' (' + lr.currentApprovalStep + '/' + lr.totalApprovalSteps + ')'" [tone]="leaveTone(lr.status)" />
                              </td>
                              <td class="py-3 text-right">
                                @if (canApprove() && (lr.status === 'Pending' || lr.status === 'ManagerApproved')) {
                                  <div class="flex justify-end gap-1.5">
                                    <p-button label="Approve Step" size="small" [loading]="submitting()" (onClick)="reviewLeave(lr, true)" />
                                    <p-button label="Reject" size="small" severity="danger" [text]="true" [loading]="submitting()" (onClick)="reviewLeave(lr, false)" />
                                  </div>
                                }
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </div>
                  }
                </div>
              </p-tabpanel>

              <p-tabpanel [value]="canReadStaff() ? '4' : '2'">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    <p-button label="Submit Exit / Resignation" icon="pi pi-sign-out" size="small" (onClick)="openExitDialog()" />
                  </div>
                  @if (exitRequests().length === 0) {
                    <app-empty-state title="No exit requests" description="Manage employee resignations, department clearances, and final settlement." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Exit #</th>
                            <th class="py-2 pr-4">Employee &amp; Type</th>
                            <th class="py-2 pr-4">Clearances</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (ex of exitRequests(); track ex.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ ex.exitNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ ex.employeeName }} ({{ ex.exitType }})</div>
                                <div class="text-xs text-[var(--text-muted)]">LWD: {{ ex.approvedLastWorkingDate || ex.requestedLastWorkingDate }}</div>
                              </td>
                              <td class="py-3 pr-4 text-xs font-mono-code">
                                IT:{{ ex.itClearanceDone ? 'OK' : 'Pending' }} &bull; Fin:{{ ex.financeClearanceDone ? 'OK' : 'Pending' }} &bull; Lib:{{ ex.libraryClearanceDone ? 'OK' : 'Pending' }} &bull; HR:{{ ex.hrExitInterviewDone ? 'OK' : 'Pending' }}
                              </td>
                              <td class="py-3 pr-4"><app-status-badge [label]="ex.status" [tone]="exitTone(ex.status)" /></td>
                              <td class="py-3 text-right">
                                <div class="flex justify-end gap-1.5">
                                  @if (canApprove() && ex.status === 'Submitted') {
                                    <p-button label="Approve Notice" size="small" severity="secondary" [outlined]="true" [loading]="submitting()" (onClick)="approveExit(ex)" />
                                  }
                                  @if (canManage() && ex.status !== 'Completed' && ex.status !== 'Withdrawn') {
                                    <p-button label="Clearances" size="small" (onClick)="openClearanceDialog(ex)" />
                                  }
                                </div>
                              </td>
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
    </div>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Designation" [(visible)]="showDesignationDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="desCode" class="block text-xs font-medium mb-1">Code *</label>
            <input id="desCode" pInputText class="w-full" [(ngModel)]="designationForm.code" placeholder="ASST-PROF" />
          </div>
          <div>
            <label for="desGrade" class="block text-xs font-medium mb-1">Grade Level</label>
            <input id="desGrade" pInputText class="w-full" [(ngModel)]="designationForm.gradeLevel" placeholder="L3" />
          </div>
        </div>
        <div>
          <label for="desTitle" class="block text-xs font-medium mb-1">Title *</label>
          <input id="desTitle" pInputText class="w-full" [(ngModel)]="designationForm.title" placeholder="Assistant Professor" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="desMin" class="block text-xs font-medium mb-1">Min Monthly Salary</label>
            <input id="desMin" pInputText type="number" class="w-full" [(ngModel)]="designationForm.minMonthlySalary" />
          </div>
          <div>
            <label for="desMax" class="block text-xs font-medium mb-1">Max Monthly Salary</label>
            <input id="desMax" pInputText type="number" class="w-full" [(ngModel)]="designationForm.maxMonthlySalary" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showDesignationDialog.set(false)" />
          <p-button label="Save Designation" icon="pi pi-check" [loading]="submitting()" (onClick)="submitDesignation()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Onboard Employee" [(visible)]="showOnboardDialog" [modal]="true" [style]="{ width: '36rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="empCode" class="block text-xs font-medium mb-1">Employee Code *</label>
            <input id="empCode" pInputText class="w-full" [(ngModel)]="onboardForm.employeeCode" placeholder="EMP-2026-01" />
          </div>
          <div>
            <label for="empType" class="block text-xs font-medium mb-1">Employment Type</label>
            <p-select inputId="empType" class="w-full" [options]="employmentTypes" optionLabel="label" optionValue="value" [(ngModel)]="onboardForm.employmentType" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="empFirst" class="block text-xs font-medium mb-1">First Name *</label>
            <input id="empFirst" pInputText class="w-full" [(ngModel)]="onboardForm.firstName" />
          </div>
          <div>
            <label for="empLast" class="block text-xs font-medium mb-1">Last Name *</label>
            <input id="empLast" pInputText class="w-full" [(ngModel)]="onboardForm.lastName" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="empEmail" class="block text-xs font-medium mb-1">Email *</label>
            <input id="empEmail" pInputText class="w-full" [(ngModel)]="onboardForm.email" />
          </div>
          <div>
            <label for="empPhone" class="block text-xs font-medium mb-1">Phone *</label>
            <input id="empPhone" pInputText class="w-full" [(ngModel)]="onboardForm.phoneNumber" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="empDept" class="block text-xs font-medium mb-1">Department</label>
            <p-select inputId="empDept" class="w-full" [options]="departmentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="onboardForm.departmentId" placeholder="Optional" />
          </div>
          <div>
            <label for="empDesig" class="block text-xs font-medium mb-1">Designation</label>
            <p-select inputId="empDesig" class="w-full" [options]="designationOptions()" optionLabel="label" optionValue="value" [(ngModel)]="onboardForm.designationId" placeholder="Optional" />
          </div>
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div>
            <label for="empDoj" class="block text-xs font-medium mb-1">Joining Date</label>
            <input id="empDoj" pInputText type="date" class="w-full" [(ngModel)]="onboardForm.dateOfJoining" />
          </div>
          <div>
            <label for="empBase" class="block text-xs font-medium mb-1">Monthly Base</label>
            <input id="empBase" pInputText type="number" class="w-full" [(ngModel)]="onboardForm.baseMonthlySalary" />
          </div>
          <div>
            <label for="empCurr" class="block text-xs font-medium mb-1">Currency</label>
            <input id="empCurr" pInputText class="w-full" [(ngModel)]="onboardForm.currencyCode" placeholder="INR" />
          </div>
        </div>
        <div class="flex items-center gap-2">
          <p-checkbox inputId="empCheck" [(ngModel)]="onboardForm.markOnboardingCompleted" [binary]="true" />
          <label for="empCheck" class="text-sm cursor-pointer">Mark onboarding checklist completed (Active immediately)</label>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showOnboardDialog.set(false)" />
          <p-button label="Onboard Employee" icon="pi pi-check" [loading]="submitting()" (onClick)="submitOnboard()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Employee Document Vault" [(visible)]="showDocumentsDialog" [modal]="true" [style]="{ width: '34rem' }">
      <div class="space-y-4 pt-2">
        @if (canManage()) {
          <div class="rounded-xl border border-[var(--border-subtle)] p-3 space-y-3">
            <div class="grid grid-cols-2 gap-3">
              <div>
                <label for="docType" class="block text-xs font-medium mb-1">Document Type</label>
                <input id="docType" pInputText class="w-full" [(ngModel)]="docForm.documentType" placeholder="Contract / ID Proof" />
              </div>
              <div>
                <label for="docTitle" class="block text-xs font-medium mb-1">Title *</label>
                <input id="docTitle" pInputText class="w-full" [(ngModel)]="docForm.title" placeholder="Signed Appointment Letter" />
              </div>
            </div>
            <div>
              <label for="docFile" class="block text-xs font-medium mb-1">File *</label>
              <input id="docFile" type="file" class="block w-full text-xs" (change)="onDocumentFileSelected($event)" />
            </div>
            <div class="flex justify-end">
              <p-button label="Upload Document" icon="pi pi-upload" size="small" [loading]="submitting()" (onClick)="submitDocumentUpload()" />
            </div>
          </div>
        }
        @if (selectedEmployeeDocs().length === 0) {
          <app-empty-state title="No documents uploaded" description="Upload appointment contracts, tax forms, or identity documents." />
        } @else {
          <div class="space-y-2">
            @for (doc of selectedEmployeeDocs(); track doc.id) {
              <div class="rounded-lg border border-[var(--border-subtle)] p-2.5 flex items-center justify-between gap-2 text-xs">
                <div>
                  <div class="font-medium">{{ doc.title }} <span class="text-[var(--text-muted)]">({{ doc.documentType }})</span></div>
                  <div class="font-mono-code text-[var(--text-muted)]">{{ doc.fileName }}</div>
                </div>
                <p-button label="Download" icon="pi pi-download" size="small" severity="secondary" [text]="true" (onClick)="downloadDocument(doc)" />
              </div>
            }
          </div>
        }
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Record Employee Attendance" [(visible)]="showAttendanceDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="attEmp" class="block text-xs font-medium mb-1">Employee *</label>
          <p-select inputId="attEmp" class="w-full" [options]="employeeOptions()" optionLabel="label" optionValue="value" [(ngModel)]="attendanceForm.employeeId" [filter]="true" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="attDate" class="block text-xs font-medium mb-1">Date</label>
            <input id="attDate" pInputText type="date" class="w-full" [(ngModel)]="attendanceForm.attendanceDate" />
          </div>
          <div>
            <label for="attStatus" class="block text-xs font-medium mb-1">Status</label>
            <p-select inputId="attStatus" class="w-full" [options]="attendanceStatuses" optionLabel="label" optionValue="value" [(ngModel)]="attendanceForm.status" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="attHrs" class="block text-xs font-medium mb-1">Worked Hours</label>
            <input id="attHrs" pInputText type="number" class="w-full" [(ngModel)]="attendanceForm.workedHours" />
          </div>
          <div>
            <label for="attOt" class="block text-xs font-medium mb-1">Overtime Hours</label>
            <input id="attOt" pInputText type="number" class="w-full" [(ngModel)]="attendanceForm.overtimeHours" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showAttendanceDialog.set(false)" />
          <p-button label="Save Attendance" icon="pi pi-check" [loading]="submitting()" (onClick)="submitAttendance()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Leave Policy" [(visible)]="showPolicyDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="lpCode" class="block text-xs font-medium mb-1">Code *</label>
            <input id="lpCode" pInputText class="w-full" [(ngModel)]="policyForm.code" placeholder="ANNUAL" />
          </div>
          <div>
            <label for="lpName" class="block text-xs font-medium mb-1">Name *</label>
            <input id="lpName" pInputText class="w-full" [(ngModel)]="policyForm.name" placeholder="Annual Earned Leave" />
          </div>
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div>
            <label for="lpDays" class="block text-xs font-medium mb-1">Annual Days</label>
            <input id="lpDays" pInputText type="number" class="w-full" [(ngModel)]="policyForm.annualAllocationDays" />
          </div>
          <div>
            <label for="lpCarry" class="block text-xs font-medium mb-1">Max Carry</label>
            <input id="lpCarry" pInputText type="number" class="w-full" [(ngModel)]="policyForm.maxCarryForwardDays" />
          </div>
          <div>
            <label for="lpSteps" class="block text-xs font-medium mb-1">Approval Steps</label>
            <input id="lpSteps" pInputText type="number" class="w-full" [(ngModel)]="policyForm.requiredApprovalSteps" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showPolicyDialog.set(false)" />
          <p-button label="Create Policy" icon="pi pi-check" [loading]="submitting()" (onClick)="submitPolicy()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Submit Leave Request" [(visible)]="showLeaveDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        @if (canManage()) {
          <div>
            <label for="lrEmp" class="block text-xs font-medium mb-1">Employee</label>
            <p-select inputId="lrEmp" class="w-full" [options]="employeeOptions()" optionLabel="label" optionValue="value" [(ngModel)]="leaveForm.employeeId" [filter]="true" />
          </div>
        }
        <div>
          <label for="lrPol" class="block text-xs font-medium mb-1">Leave Policy *</label>
          <p-select inputId="lrPol" class="w-full" [options]="policyOptions()" optionLabel="label" optionValue="value" [(ngModel)]="leaveForm.leavePolicyId" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="lrFrom" class="block text-xs font-medium mb-1">From Date</label>
            <input id="lrFrom" pInputText type="date" class="w-full" [(ngModel)]="leaveForm.fromDate" />
          </div>
          <div>
            <label for="lrTo" class="block text-xs font-medium mb-1">To Date</label>
            <input id="lrTo" pInputText type="date" class="w-full" [(ngModel)]="leaveForm.toDate" />
          </div>
        </div>
        <div>
          <label for="lrReason" class="block text-xs font-medium mb-1">Reason *</label>
          <textarea id="lrReason" pTextarea class="w-full" rows="2" [(ngModel)]="leaveForm.reason"></textarea>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showLeaveDialog.set(false)" />
          <p-button label="Submit Leave" icon="pi pi-check" [loading]="submitting()" (onClick)="submitLeave()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Submit Exit / Resignation Request" [(visible)]="showExitDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        @if (canManage()) {
          <div>
            <label for="exEmp" class="block text-xs font-medium mb-1">Employee</label>
            <p-select inputId="exEmp" class="w-full" [options]="employeeOptions()" optionLabel="label" optionValue="value" [(ngModel)]="exitForm.employeeId" [filter]="true" />
          </div>
        }
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="exType" class="block text-xs font-medium mb-1">Exit Type</label>
            <p-select inputId="exType" class="w-full" [options]="exitTypes" optionLabel="label" optionValue="value" [(ngModel)]="exitForm.exitType" />
          </div>
          <div>
            <label for="exLwd" class="block text-xs font-medium mb-1">Requested LWD</label>
            <input id="exLwd" pInputText type="date" class="w-full" [(ngModel)]="exitForm.requestedLastWorkingDate" />
          </div>
        </div>
        <div>
          <label for="exReason" class="block text-xs font-medium mb-1">Reason *</label>
          <textarea id="exReason" pTextarea class="w-full" rows="2" [(ngModel)]="exitForm.reason"></textarea>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showExitDialog.set(false)" />
          <p-button label="Submit Exit" icon="pi pi-check" [loading]="submitting()" (onClick)="submitExit()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Exit Clearances &amp; Settlement" [(visible)]="showClearanceDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-3 pt-2">
        <div class="flex items-center gap-2"><p-checkbox inputId="clIt" [(ngModel)]="clearanceForm.itClearanceDone" [binary]="true" /><label for="clIt" class="text-sm">IT Asset Clearance</label></div>
        <div class="flex items-center gap-2"><p-checkbox inputId="clFin" [(ngModel)]="clearanceForm.financeClearanceDone" [binary]="true" /><label for="clFin" class="text-sm">Finance Clearance</label></div>
        <div class="flex items-center gap-2"><p-checkbox inputId="clLib" [(ngModel)]="clearanceForm.libraryClearanceDone" [binary]="true" /><label for="clLib" class="text-sm">Library Clearance</label></div>
        <div class="flex items-center gap-2"><p-checkbox inputId="clHr" [(ngModel)]="clearanceForm.hrExitInterviewDone" [binary]="true" /><label for="clHr" class="text-sm">HR Exit Interview</label></div>
        <div>
          <label for="clFnf" class="block text-xs font-medium mb-1">Full &amp; Final Settlement Amount</label>
          <input id="clFnf" pInputText type="number" class="w-full" [(ngModel)]="clearanceForm.fullAndFinalAmount" />
        </div>
        <div class="flex items-center gap-2"><p-checkbox inputId="clDone" [(ngModel)]="clearanceForm.markCompleted" [binary]="true" /><label for="clDone" class="text-sm font-medium">Finalize Exit &amp; Mark Employee Exited</label></div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showClearanceDialog.set(false)" />
          <p-button label="Save Clearances" icon="pi pi-check" [loading]="submitting()" (onClick)="submitClearance()" />
        </div>
      </div>
    </p-dialog>
  `
})
export class HrWorkspacePage implements OnInit {
  private readonly api = inject(HrPlacementApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);

  protected readonly departments = signal<HrDepartmentSummaryDto[]>([]);
  protected readonly designations = signal<HrDesignationDto[]>([]);
  protected readonly employees = signal<HrEmployeeDto[]>([]);
  protected readonly leavePolicies = signal<HrLeavePolicyDto[]>([]);
  protected readonly leaveRequests = signal<HrLeaveRequestDto[]>([]);
  protected readonly attendance = signal<HrAttendanceRecordDto[]>([]);
  protected readonly exitRequests = signal<HrExitRequestDto[]>([]);
  protected readonly report = signal<HrReportDto | null>(null);
  protected readonly selectedEmployeeDocs = signal<HrEmployeeDocumentDto[]>([]);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected searchTerm = '';
  protected selectedEmployeeForDocs: HrEmployeeDto | null = null;
  protected selectedDocumentFile: File | null = null;
  protected selectedExit: HrExitRequestDto | null = null;

  protected readonly showDesignationDialog = signal(false);
  protected readonly showOnboardDialog = signal(false);
  protected readonly showDocumentsDialog = signal(false);
  protected readonly showAttendanceDialog = signal(false);
  protected readonly showPolicyDialog = signal(false);
  protected readonly showLeaveDialog = signal(false);
  protected readonly showExitDialog = signal(false);
  protected readonly showClearanceDialog = signal(false);

  protected readonly employmentTypes: { label: string; value: HrEmploymentType }[] = [
    { label: 'Full Time', value: 'FullTime' },
    { label: 'Part Time', value: 'PartTime' },
    { label: 'Contract', value: 'Contract' },
    { label: 'Visiting', value: 'Visiting' },
    { label: 'Intern', value: 'Intern' }
  ];

  protected readonly attendanceStatuses: { label: string; value: HrAttendanceStatus }[] = [
    { label: 'Present', value: 'Present' },
    { label: 'Work From Home', value: 'WorkFromHome' },
    { label: 'Half Day', value: 'HalfDay' },
    { label: 'Absent (LOP)', value: 'Absent' },
    { label: 'On Leave', value: 'OnLeave' }
  ];

  protected readonly exitTypes: { label: string; value: HrExitType }[] = [
    { label: 'Resignation', value: 'Resignation' },
    { label: 'Retirement', value: 'Retirement' },
    { label: 'Contract End', value: 'ContractEnd' },
    { label: 'Termination', value: 'Termination' }
  ];

  protected designationForm = { code: '', title: '', gradeLevel: 'L1', minMonthlySalary: 2000, maxMonthlySalary: 6000 };
  protected onboardForm = {
    employeeCode: '',
    firstName: '',
    lastName: '',
    email: '',
    phoneNumber: '',
    dateOfJoining: new Date().toISOString().slice(0, 10),
    employmentType: 'FullTime' as HrEmploymentType,
    departmentId: '',
    designationId: '',
    baseMonthlySalary: 45000,
    currencyCode: 'INR',
    markOnboardingCompleted: true
  };
  protected docForm = { documentType: 'Contract', title: '' };
  protected attendanceForm = {
    employeeId: '',
    attendanceDate: new Date().toISOString().slice(0, 10),
    status: 'Present' as HrAttendanceStatus,
    workedHours: 8,
    overtimeHours: 0
  };
  protected policyForm = { code: '', name: '', annualAllocationDays: 18, maxCarryForwardDays: 5, requiredApprovalSteps: 2 };
  protected leaveForm = {
    employeeId: '',
    leavePolicyId: '',
    fromDate: new Date().toISOString().slice(0, 10),
    toDate: new Date().toISOString().slice(0, 10),
    reason: ''
  };
  protected exitForm = {
    employeeId: '',
    resignationDate: new Date().toISOString().slice(0, 10),
    requestedLastWorkingDate: new Date().toISOString().slice(0, 10),
    exitType: 'Resignation' as HrExitType,
    reason: ''
  };
  protected clearanceForm = {
    itClearanceDone: false,
    financeClearanceDone: false,
    libraryClearanceDone: false,
    hrExitInterviewDone: false,
    fullAndFinalAmount: 0,
    markCompleted: false
  };

  protected readonly canReadStaff = () => this.auth.hasPermission('hr.read');
  protected readonly canManage = () => this.auth.hasPermission('hr.manage');
  protected readonly canApprove = () => this.auth.hasPermission('hr.approve');

  protected readonly departmentOptions = computed(() => this.departments().map((d) => ({ label: d.name, value: d.id })));
  protected readonly designationOptions = computed(() => this.designations().map((d) => ({ label: `${d.title} (${d.gradeLevel})`, value: d.id })));
  protected readonly employeeOptions = computed(() => this.employees().map((e) => ({ label: `${e.fullName} (${e.employeeCode})`, value: e.id })));
  protected readonly policyOptions = computed(() => this.leavePolicies().map((p) => ({ label: `${p.name} (${p.annualAllocationDays}d)`, value: p.id })));

  protected readonly departmentBars = computed<BarDatum[]>(() =>
    this.departments().map((d) => ({ label: d.name, value: d.activeEmployeesCount, subLabel: d.code }))
  );

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const policiesPromise = firstValueFrom(this.api.getLeavePolicies(collegeId));
      const leavesPromise = firstValueFrom(this.api.getLeaveRequests(collegeId));
      const attPromise = firstValueFrom(this.api.getAttendance(collegeId));
      const exitsPromise = firstValueFrom(this.api.getExitRequests(collegeId));

      if (this.canReadStaff()) {
        const [depts, desigs, emps, pols, leaves, att, exits, rep] = await Promise.all([
          firstValueFrom(this.api.getDepartmentsSummary(collegeId)),
          firstValueFrom(this.api.getDesignations(collegeId)),
          firstValueFrom(this.api.getEmployees(collegeId, this.searchTerm || undefined)),
          policiesPromise,
          leavesPromise,
          attPromise,
          exitsPromise,
          firstValueFrom(this.api.getHrReport(collegeId))
        ]);
        this.departments.set(depts);
        this.designations.set(desigs);
        this.employees.set(emps);
        this.leavePolicies.set(pols);
        this.leaveRequests.set(leaves);
        this.attendance.set(att);
        this.exitRequests.set(exits);
        this.report.set(rep);
      } else {
        const [pols, leaves, att, exits] = await Promise.all([policiesPromise, leavesPromise, attPromise, exitsPromise]);
        this.leavePolicies.set(pols);
        this.leaveRequests.set(leaves);
        this.attendance.set(att);
        this.exitRequests.set(exits);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadEmployees(): Promise<void> {
    try {
      this.employees.set(await firstValueFrom(this.api.getEmployees(this.context.selectedCollegeId(), this.searchTerm || undefined)));
    } catch (err) {
      this.notify.error('Search failed', parseApiError(err).detail);
    }
  }

  openDesignationDialog(): void {
    this.designationForm = { code: '', title: '', gradeLevel: 'L1', minMonthlySalary: 2000, maxMonthlySalary: 6000 };
    this.showDesignationDialog.set(true);
  }

  async submitDesignation(): Promise<void> {
    if (!this.designationForm.code.trim() || !this.designationForm.title.trim()) {
      this.notify.warn('Missing details', 'Designation code and title are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createDesignation({
          collegeId: this.context.selectedCollegeId(),
          code: this.designationForm.code.trim(),
          title: this.designationForm.title.trim(),
          gradeLevel: this.designationForm.gradeLevel.trim() || 'L1',
          minMonthlySalary: Number(this.designationForm.minMonthlySalary),
          maxMonthlySalary: Number(this.designationForm.maxMonthlySalary)
        })
      );
      this.showDesignationDialog.set(false);
      this.notify.success('Designation saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openOnboardDialog(): void {
    this.onboardForm = {
      employeeCode: '',
      firstName: '',
      lastName: '',
      email: '',
      phoneNumber: '',
      dateOfJoining: new Date().toISOString().slice(0, 10),
      employmentType: 'FullTime',
      departmentId: '',
      designationId: '',
      baseMonthlySalary: 45000,
      currencyCode: 'INR',
      markOnboardingCompleted: true
    };
    this.showOnboardDialog.set(true);
  }

  async submitOnboard(): Promise<void> {
    if (!this.onboardForm.employeeCode.trim() || !this.onboardForm.firstName.trim() || !this.onboardForm.email.trim()) {
      this.notify.warn('Missing fields', 'Employee code, name, and email are required.');
      return;
    }
    this.submitting.set(true);
    try {
      const base = Number(this.onboardForm.baseMonthlySalary);
      await firstValueFrom(
        this.api.onboardEmployee({
          collegeId: this.context.selectedCollegeId(),
          employeeCode: this.onboardForm.employeeCode.trim(),
          firstName: this.onboardForm.firstName.trim(),
          lastName: this.onboardForm.lastName.trim(),
          email: this.onboardForm.email.trim(),
          phoneNumber: this.onboardForm.phoneNumber.trim() || '555-0000',
          dateOfJoining: this.onboardForm.dateOfJoining,
          employmentType: this.onboardForm.employmentType,
          departmentId: this.onboardForm.departmentId || null,
          designationId: this.onboardForm.designationId || null,
          reportingManagerId: null,
          salaryStructureId: null,
          baseMonthlySalary: base,
          annualCtc: base * 12,
          currencyCode: this.onboardForm.currencyCode.trim() || 'INR',
          markOnboardingCompleted: this.onboardForm.markOnboardingCompleted
        })
      );
      this.showOnboardDialog.set(false);
      this.notify.success('Employee onboarded');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Onboarding failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async openDocumentsDialog(emp: HrEmployeeDto): Promise<void> {
    this.selectedEmployeeForDocs = emp;
    this.selectedDocumentFile = null;
    this.docForm = { documentType: 'Contract', title: '' };
    this.showDocumentsDialog.set(true);
    try {
      this.selectedEmployeeDocs.set(await firstValueFrom(this.api.getEmployeeDocuments(emp.id, this.context.selectedCollegeId())));
    } catch (err) {
      this.notify.error('Failed to load documents', parseApiError(err).detail);
    }
  }

  onDocumentFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedDocumentFile = input.files?.[0] ?? null;
  }

  async submitDocumentUpload(): Promise<void> {
    if (!this.selectedEmployeeForDocs || !this.docForm.title.trim() || !this.selectedDocumentFile) {
      this.notify.warn('Missing file or title', 'Provide document title and file.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.uploadEmployeeDocument(
          this.selectedEmployeeForDocs.id,
          this.context.selectedCollegeId(),
          this.docForm.documentType.trim() || 'General',
          this.docForm.title.trim(),
          this.selectedDocumentFile
        )
      );
      this.selectedEmployeeDocs.set(
        await firstValueFrom(this.api.getEmployeeDocuments(this.selectedEmployeeForDocs.id, this.context.selectedCollegeId()))
      );
      this.docForm = { documentType: 'Contract', title: '' };
      this.selectedDocumentFile = null;
      this.notify.success('Document uploaded');
    } catch (err) {
      this.notify.error('Upload failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async downloadDocument(doc: HrEmployeeDocumentDto): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.downloadEmployeeDocument(doc.id, this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = doc.fileName;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      this.notify.error('Download failed', parseApiError(err).detail);
    }
  }

  openAttendanceDialog(): void {
    this.attendanceForm = {
      employeeId: this.employees()[0]?.id ?? '',
      attendanceDate: new Date().toISOString().slice(0, 10),
      status: 'Present',
      workedHours: 8,
      overtimeHours: 0
    };
    this.showAttendanceDialog.set(true);
  }

  async submitAttendance(): Promise<void> {
    if (!this.attendanceForm.employeeId) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.recordAttendance({
          collegeId: this.context.selectedCollegeId(),
          employeeId: this.attendanceForm.employeeId,
          attendanceDate: this.attendanceForm.attendanceDate,
          status: this.attendanceForm.status,
          checkInAtUtc: null,
          checkOutAtUtc: null,
          workedHours: Number(this.attendanceForm.workedHours),
          overtimeHours: Number(this.attendanceForm.overtimeHours),
          remarks: null
        })
      );
      this.showAttendanceDialog.set(false);
      this.notify.success('Attendance recorded');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Failed to log attendance', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openPolicyDialog(): void {
    this.policyForm = { code: '', name: '', annualAllocationDays: 18, maxCarryForwardDays: 5, requiredApprovalSteps: 2 };
    this.showPolicyDialog.set(true);
  }

  async submitPolicy(): Promise<void> {
    if (!this.policyForm.code.trim() || !this.policyForm.name.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createLeavePolicy({
          collegeId: this.context.selectedCollegeId(),
          code: this.policyForm.code.trim(),
          name: this.policyForm.name.trim(),
          annualAllocationDays: Number(this.policyForm.annualAllocationDays),
          maxCarryForwardDays: Number(this.policyForm.maxCarryForwardDays),
          isPaidLeave: true,
          requiredApprovalSteps: Number(this.policyForm.requiredApprovalSteps),
          approvalWorkflowId: null
        })
      );
      this.showPolicyDialog.set(false);
      this.notify.success('Leave policy created');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Failed to save policy', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openLeaveDialog(): void {
    this.leaveForm = {
      employeeId: this.employees()[0]?.id ?? '',
      leavePolicyId: this.leavePolicies()[0]?.id ?? '',
      fromDate: new Date().toISOString().slice(0, 10),
      toDate: new Date().toISOString().slice(0, 10),
      reason: ''
    };
    this.showLeaveDialog.set(true);
  }

  async submitLeave(): Promise<void> {
    if (!this.leaveForm.leavePolicyId || !this.leaveForm.reason.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createLeaveRequest({
          collegeId: this.context.selectedCollegeId(),
          employeeId: this.leaveForm.employeeId || null,
          leavePolicyId: this.leaveForm.leavePolicyId,
          fromDate: this.leaveForm.fromDate,
          toDate: this.leaveForm.toDate,
          reason: this.leaveForm.reason.trim()
        })
      );
      this.showLeaveDialog.set(false);
      this.notify.success('Leave request submitted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Leave submission failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async reviewLeave(lr: HrLeaveRequestDto, approve: boolean): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.reviewLeaveRequest(lr.id, { collegeId: this.context.selectedCollegeId(), approve, notes: approve ? 'Approved' : 'Rejected' })
      );
      this.notify.success(approve ? 'Leave step approved' : 'Leave request rejected');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Review failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openExitDialog(): void {
    this.exitForm = {
      employeeId: this.employees()[0]?.id ?? '',
      resignationDate: new Date().toISOString().slice(0, 10),
      requestedLastWorkingDate: new Date().toISOString().slice(0, 10),
      exitType: 'Resignation',
      reason: ''
    };
    this.showExitDialog.set(true);
  }

  async submitExit(): Promise<void> {
    if (!this.exitForm.reason.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createExitRequest({
          collegeId: this.context.selectedCollegeId(),
          employeeId: this.exitForm.employeeId || null,
          resignationDate: this.exitForm.resignationDate,
          requestedLastWorkingDate: this.exitForm.requestedLastWorkingDate,
          exitType: this.exitForm.exitType,
          reason: this.exitForm.reason.trim()
        })
      );
      this.showExitDialog.set(false);
      this.notify.success('Exit request submitted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Exit submission failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async approveExit(ex: HrExitRequestDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.approveExitRequest(ex.id, ex.requestedLastWorkingDate, this.context.selectedCollegeId()));
      this.notify.success('Exit notice approved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Approval failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openClearanceDialog(ex: HrExitRequestDto): void {
    this.selectedExit = ex;
    this.clearanceForm = {
      itClearanceDone: ex.itClearanceDone,
      financeClearanceDone: ex.financeClearanceDone,
      libraryClearanceDone: ex.libraryClearanceDone,
      hrExitInterviewDone: ex.hrExitInterviewDone,
      fullAndFinalAmount: ex.fullAndFinalAmount,
      markCompleted: false
    };
    this.showClearanceDialog.set(true);
  }

  async submitClearance(): Promise<void> {
    if (!this.selectedExit) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.updateExitClearance(this.selectedExit.id, {
          collegeId: this.context.selectedCollegeId(),
          itClearanceDone: this.clearanceForm.itClearanceDone,
          financeClearanceDone: this.clearanceForm.financeClearanceDone,
          libraryClearanceDone: this.clearanceForm.libraryClearanceDone,
          hrExitInterviewDone: this.clearanceForm.hrExitInterviewDone,
          fullAndFinalAmount: Number(this.clearanceForm.fullAndFinalAmount),
          settlementNotes: 'Processed in HR Console',
          markCompleted: this.clearanceForm.markCompleted
        })
      );
      this.showClearanceDialog.set(false);
      this.notify.success('Exit clearance updated');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Clearance update failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async exportExcel(): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportHrReport(this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'hr-workforce-report.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('HR report exported');
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }

  protected employmentTone(s: HrEmploymentStatus): BadgeTone {
    switch (s) {
      case 'Active': return 'success';
      case 'Onboarding':
      case 'Probation': return 'info';
      case 'OnNotice': return 'warning';
      case 'Exited':
      case 'Terminated': return 'neutral';
    }
  }

  protected attendanceTone(s: HrAttendanceStatus): BadgeTone {
    switch (s) {
      case 'Present':
      case 'WorkFromHome': return 'success';
      case 'OnLeave':
      case 'Holiday': return 'info';
      case 'HalfDay': return 'warning';
      case 'Absent': return 'danger';
    }
  }

  protected leaveTone(s: HrLeaveRequestStatus): BadgeTone {
    switch (s) {
      case 'Approved': return 'success';
      case 'Pending':
      case 'ManagerApproved': return 'info';
      case 'Rejected': return 'danger';
      case 'Cancelled': return 'neutral';
    }
  }

  protected exitTone(s: HrExitStatus): BadgeTone {
    switch (s) {
      case 'Completed': return 'success';
      case 'Submitted':
      case 'Approved':
      case 'ClearanceInProgress': return 'warning';
      case 'Withdrawn': return 'neutral';
    }
  }
}
