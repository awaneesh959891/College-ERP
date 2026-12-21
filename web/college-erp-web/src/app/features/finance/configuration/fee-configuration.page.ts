import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AcademicYear, Course, Semester } from '@core/admin/admin.models';
import { FinanceApiService } from '@core/finance/finance-api.service';
import {
  ConcessionOrScholarshipKind,
  ConcessionScholarshipScheme,
  DiscountType,
  FeeComponentCategory,
  FeeStructure,
  FeeStructureLineInput,
  InstallmentPlanTemplate,
  LateFeeRuleType,
  StudentFeeAssignment,
  TaxCalculationMode,
  TaxConfiguration
} from '@core/finance/finance.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { StudentListItem } from '@core/students/students.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-fee-configuration-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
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
        eyebrow="Fees, Taxes, Scholarships & Billing Rules"
        title="Fee Configuration Studio"
        subtitle="Configure tax rules, course and semester fee structures, installment splits, concessions/scholarships, late fees, and assign student fee plans."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Apply Overdue Late Fees" icon="pi pi-exclamation-triangle" severity="warn" [outlined]="true" size="small" (onClick)="applyLateFees()" />
          <p-button label="Assign Fee to Student" icon="pi pi-user-plus" size="small" (onClick)="assignModalOpen = true" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && structures().length === 0 && taxes().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        <p-tabs [(value)]="activeTab">
          <p-tablist>
            <p-tab value="structures">Fee Structures ({{ structures().length }})</p-tab>
            <p-tab value="assignments">Student Assignments ({{ assignments().length }})</p-tab>
            <p-tab value="installments">Installment Plans ({{ installmentPlans().length }})</p-tab>
            <p-tab value="concessions">Concessions & Scholarships ({{ schemes().length }})</p-tab>
            <p-tab value="taxes">Tax Rules ({{ taxes().length }})</p-tab>
          </p-tablist>

          <p-tabpanels>
            <p-tabpanel value="structures">
              <div class="space-y-4 pt-2">
                <div class="flex justify-end gap-2">
                  <p-button label="Batch Assign by Course" icon="pi pi-users" severity="secondary" [outlined]="true" size="small" (onClick)="batchModalOpen = true" />
                  <p-button label="New Fee Structure" icon="pi pi-plus" size="small" (onClick)="structureModalOpen = true" />
                </div>

                @if (structures().length === 0) {
                  <app-empty-state title="No fee structures configured" description="Create course-wise or semester-wise fee templates with tax rules and late-fee surcharges." />
                } @else {
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
                    @for (fs of structures(); track fs.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-3">
                        <div class="flex items-start justify-between gap-2">
                          <div>
                            <div class="font-mono-code text-xs text-[var(--text-muted)]">{{ fs.code }} · {{ fs.courseName || 'All Courses' }} {{ fs.semesterName ? '· ' + fs.semesterName : '' }}</div>
                            <h3 class="text-base font-semibold text-[var(--text-primary)] m-0">{{ fs.name }}</h3>
                          </div>
                          <app-status-badge [label]="fs.isActive ? 'Active' : 'Inactive'" [tone]="fs.isActive ? 'success' : 'neutral'" />
                        </div>

                        <div class="grid grid-cols-3 gap-2 rounded-xl bg-[var(--surface-muted)] p-3 text-xs">
                          <div><span class="text-[var(--text-muted)] block">Base Fee</span><span class="font-mono-code font-semibold">{{ fs.currencyCode }} {{ fs.totalBaseAmount.toFixed(2) }}</span></div>
                          <div><span class="text-[var(--text-muted)] block">Est. Tax</span><span class="font-mono-code font-semibold">{{ fs.currencyCode }} {{ fs.estimatedTaxAmount.toFixed(2) }}</span></div>
                          <div><span class="text-[var(--text-muted)] block">Total Scheduled</span><span class="font-mono-code font-semibold text-[var(--brand-primary)]">{{ fs.currencyCode }} {{ fs.totalScheduledAmount.toFixed(2) }}</span></div>
                        </div>

                        <div class="space-y-1 text-xs">
                          @for (ln of fs.lines; track ln.id) {
                            <div class="flex items-center justify-between py-1 border-b border-[var(--border-subtle)] last:border-b-0">
                              <span>{{ ln.componentCode }} · {{ ln.componentName }} <span class="text-[var(--text-muted)]">({{ ln.category }})</span></span>
                              <span class="font-mono-code">{{ fs.currencyCode }} {{ ln.amount.toFixed(2) }} {{ ln.taxCode ? '+ ' + ln.taxCode : '' }}</span>
                            </div>
                          }
                        </div>

                        <div class="text-[11px] text-[var(--text-muted)]">
                          Due in {{ fs.dueDaysAfterAssignment }}d · Grace {{ fs.lateFeeGraceDays }}d · Late fee: {{ fs.lateFeeRuleType }} ({{ fs.lateFeeValue }})
                        </div>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="assignments">
              <div class="space-y-4 pt-2">
                @if (assignments().length === 0) {
                  <app-empty-state title="No student fee assignments yet" description="Assign a fee structure to an individual student or batch-assign across a course/semester." />
                } @else {
                  <div class="overflow-x-auto rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)]">
                    <table class="w-full text-sm text-left border-collapse">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                          <th class="p-3">Student</th>
                          <th class="p-3">Fee Plan</th>
                          <th class="p-3">Invoice</th>
                          <th class="p-3 text-right">Net Payable</th>
                          <th class="p-3 text-right">Concession</th>
                          <th class="p-3 text-right">Late Fee</th>
                          <th class="p-3 text-right">Balance</th>
                          <th class="p-3">Action</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-[var(--border-subtle)]">
                        @for (asg of assignments(); track asg.id) {
                          <tr class="hover:bg-[var(--surface-hover)]">
                            <td class="p-3">
                              <div class="font-medium">{{ asg.studentName }}</div>
                              <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ asg.studentIdNumber }}</div>
                            </td>
                            <td class="p-3 text-xs">{{ asg.feeStructureName }}<div class="text-[var(--text-muted)]">{{ asg.installmentPlanName || 'Single Invoice' }}</div></td>
                            <td class="p-3 font-mono-code text-xs">{{ asg.invoiceNumber }}</td>
                            <td class="p-3 text-right font-mono-code">{{ asg.currencyCode }} {{ asg.netPayableAmount.toFixed(2) }}</td>
                            <td class="p-3 text-right font-mono-code text-emerald-600">{{ asg.concessionAmount.toFixed(2) }}</td>
                            <td class="p-3 text-right font-mono-code text-amber-600">{{ asg.lateFeeAmount.toFixed(2) }}</td>
                            <td class="p-3 text-right font-mono-code font-semibold">{{ asg.balanceAmount.toFixed(2) }}</td>
                            <td class="p-3">
                              <p-button label="Scholarship" icon="pi pi-gift" severity="secondary" [outlined]="true" size="small" (onClick)="openAwardModal(asg.id)" />
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="installments">
              <div class="space-y-4 pt-2">
                <div class="flex justify-end"><p-button label="New Installment Plan" icon="pi pi-plus" size="small" (onClick)="planModalOpen = true" /></div>
                @if (installmentPlans().length === 0) {
                  <app-empty-state title="No installment plans yet" description="Define reusable installment split templates (e.g., 50/50 or 40/30/30)." />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                    @for (p of installmentPlans(); track p.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                        <div class="flex items-center justify-between">
                          <span class="font-mono-code text-xs font-semibold">{{ p.code }}</span>
                          @if (p.isDefault) {
                            <app-status-badge label="Default" tone="info" />
                          }
                        </div>
                        <h3 class="text-sm font-semibold m-0">{{ p.name }}</h3>
                        <p class="text-xs text-[var(--text-muted)] m-0">{{ p.installmentCount }} installments · every {{ p.intervalDays }} days</p>
                        <div class="font-mono-code text-xs bg-[var(--surface-muted)] rounded-lg px-2.5 py-1.5">Splits: {{ p.splitPercentagesCsv }}%</div>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="concessions">
              <div class="space-y-4 pt-2">
                <div class="flex justify-end"><p-button label="New Scheme" icon="pi pi-plus" size="small" (onClick)="schemeModalOpen = true" /></div>
                @if (schemes().length === 0) {
                  <app-empty-state title="No concession or scholarship schemes" description="Configure merit scholarships, sibling concessions, financial aid grants, or waivers." />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                    @for (sc of schemes(); track sc.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                        <div class="flex items-center justify-between">
                          <span class="font-mono-code text-xs font-semibold">{{ sc.code }}</span>
                          <app-status-badge [label]="sc.kind" tone="info" />
                        </div>
                        <h3 class="text-sm font-semibold m-0">{{ sc.name }}</h3>
                        <div class="text-xs font-mono-code">
                          {{ sc.discountType === 'Percentage' ? sc.discountValue + '%' : sc.discountValue.toFixed(2) }} off
                          {{ sc.maxCapAmount ? '(cap ' + sc.maxCapAmount.toFixed(2) + ')' : '' }}
                        </div>
                        @if (sc.sponsorName) {
                          <div class="text-xs text-[var(--text-muted)]">Sponsor: {{ sc.sponsorName }}</div>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="taxes">
              <div class="space-y-4 pt-2">
                <div class="flex justify-end"><p-button label="New Tax Rule" icon="pi pi-plus" size="small" (onClick)="taxModalOpen = true" /></div>
                @if (taxes().length === 0) {
                  <app-empty-state title="No tax rules configured" description="Configure GST, VAT, or educational levy rules where applicable." />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                    @for (tx of taxes(); track tx.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 space-y-2">
                        <div class="flex items-center justify-between">
                          <span class="font-mono-code text-xs font-semibold">{{ tx.code }}</span>
                          <app-status-badge [label]="tx.calculationMode" tone="neutral" />
                        </div>
                        <h3 class="text-sm font-semibold m-0">{{ tx.name }}</h3>
                        <div class="text-lg font-semibold font-mono-code text-[var(--brand-primary)]">{{ tx.ratePercent }}%</div>
                        @if (tx.registrationNumber) {
                          <div class="text-xs text-[var(--text-muted)] font-mono-code">Reg #: {{ tx.registrationNumber }}</div>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="taxModalOpen" header="Configure Tax Rule" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <div><label for="tx-code" class="text-xs font-medium">Code *</label><input id="tx-code" pInputText [(ngModel)]="taxForm.code" class="w-full mt-1" placeholder="GST-18" /></div>
          <div><label for="tx-name" class="text-xs font-medium">Name *</label><input id="tx-name" pInputText [(ngModel)]="taxForm.name" class="w-full mt-1" placeholder="Education GST 18%" /></div>
          <div class="grid grid-cols-2 gap-2">
            <div><label for="tx-rate" class="text-xs font-medium">Rate %</label><input id="tx-rate" type="number" pInputText [(ngModel)]="taxForm.ratePercent" class="w-full mt-1" /></div>
            <div><label for="tx-mode" class="text-xs font-medium">Mode</label><p-select inputId="tx-mode" [options]="taxModes" [(ngModel)]="taxForm.calculationMode" styleClass="w-full mt-1" /></div>
          </div>
          <div><label for="tx-reg" class="text-xs font-medium">Tax Registration #</label><input id="tx-reg" pInputText [(ngModel)]="taxForm.registrationNumber" class="w-full mt-1" /></div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="taxModalOpen = false" />
            <p-button label="Save Tax Rule" icon="pi pi-check" (onClick)="saveTax()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="structureModalOpen" header="Create Fee Structure" [modal]="true" [style]="{ width: '38rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-2 gap-2">
            <div><label for="fs-code" class="text-xs font-medium">Code *</label><input id="fs-code" pInputText [(ngModel)]="structureForm.code" class="w-full mt-1" placeholder="BTECH-SEM1" /></div>
            <div><label for="fs-name" class="text-xs font-medium">Structure Name *</label><input id="fs-name" pInputText [(ngModel)]="structureForm.name" class="w-full mt-1" placeholder="B.Tech Semester 1 Fees" /></div>
          </div>
          <div class="grid grid-cols-3 gap-2">
            <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="structureForm.courseId" placeholder="Course (Optional)" styleClass="w-full" />
            <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="structureForm.academicYearId" placeholder="Academic Year" styleClass="w-full" />
            <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="structureForm.semesterId" placeholder="Semester" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-4 gap-2">
            <div><label for="fs-cur" class="text-xs font-medium">Currency</label><input id="fs-cur" pInputText [(ngModel)]="structureForm.currencyCode" class="w-full mt-1" /></div>
            <div><label for="fs-due" class="text-xs font-medium">Due Days</label><input id="fs-due" type="number" pInputText [(ngModel)]="structureForm.dueDaysAfterAssignment" class="w-full mt-1" /></div>
            <div><label for="fs-grace" class="text-xs font-medium">Grace Days</label><input id="fs-grace" type="number" pInputText [(ngModel)]="structureForm.lateFeeGraceDays" class="w-full mt-1" /></div>
            <div><label for="fs-lateval" class="text-xs font-medium">Late Fee Amt</label><input id="fs-lateval" type="number" pInputText [(ngModel)]="structureForm.lateFeeValue" class="w-full mt-1" /></div>
          </div>
          <div class="rounded-xl border border-[var(--border-subtle)] p-3 space-y-2">
            <div class="flex items-center justify-between">
              <span class="text-xs font-semibold">Fee Component Lines</span>
              <p-button label="Add Line" icon="pi pi-plus" size="small" severity="secondary" [text]="true" (onClick)="addStructureLine()" />
            </div>
            @for (ln of structureForm.lines; track $index) {
              <div class="grid grid-cols-12 gap-2 items-center">
                <input pInputText [(ngModel)]="ln.componentCode" placeholder="Code" class="col-span-2" />
                <input pInputText [(ngModel)]="ln.componentName" placeholder="Component Name" class="col-span-4" />
                <p-select [options]="componentCategories" [(ngModel)]="ln.category" styleClass="col-span-2 w-full" />
                <input type="number" pInputText [(ngModel)]="ln.amount" placeholder="Amount" class="col-span-2" />
                <p-select [options]="taxes()" optionLabel="code" optionValue="id" [(ngModel)]="ln.taxConfigurationId" placeholder="No Tax" [showClear]="true" styleClass="col-span-2 w-full" />
              </div>
            }
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="structureModalOpen = false" />
            <p-button label="Save Fee Structure" icon="pi pi-check" (onClick)="saveStructure()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="planModalOpen" header="Create Installment Plan Template" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <div><label for="ip-code" class="text-xs font-medium">Code *</label><input id="ip-code" pInputText [(ngModel)]="planForm.code" class="w-full mt-1" placeholder="2-INST" /></div>
          <div><label for="ip-name" class="text-xs font-medium">Name *</label><input id="ip-name" pInputText [(ngModel)]="planForm.name" class="w-full mt-1" placeholder="Two Equal Installments" /></div>
          <div class="grid grid-cols-2 gap-2">
            <div><label for="ip-cnt" class="text-xs font-medium">Count</label><input id="ip-cnt" type="number" pInputText [(ngModel)]="planForm.installmentCount" class="w-full mt-1" /></div>
            <div><label for="ip-int" class="text-xs font-medium">Interval Days</label><input id="ip-int" type="number" pInputText [(ngModel)]="planForm.intervalDays" class="w-full mt-1" /></div>
          </div>
          <div><label for="ip-csv" class="text-xs font-medium">Split % CSV (must sum to 100)</label><input id="ip-csv" pInputText [(ngModel)]="planForm.splitPercentagesCsv" class="w-full mt-1" placeholder="50,50" /></div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="planModalOpen = false" />
            <p-button label="Save Plan" icon="pi pi-check" (onClick)="savePlan()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="schemeModalOpen" header="Configure Concession / Scholarship Scheme" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-2 gap-2">
            <div><label for="sc-code" class="text-xs font-medium">Code *</label><input id="sc-code" pInputText [(ngModel)]="schemeForm.code" class="w-full mt-1" placeholder="MERIT-25" /></div>
            <div><label for="sc-name" class="text-xs font-medium">Name *</label><input id="sc-name" pInputText [(ngModel)]="schemeForm.name" class="w-full mt-1" placeholder="Merit Scholarship 25%" /></div>
          </div>
          <div class="grid grid-cols-3 gap-2">
            <p-select [options]="concessionKinds" [(ngModel)]="schemeForm.kind" styleClass="w-full" />
            <p-select [options]="discountTypes" [(ngModel)]="schemeForm.discountType" styleClass="w-full" />
            <input type="number" pInputText [(ngModel)]="schemeForm.discountValue" placeholder="Value" />
          </div>
          <div class="grid grid-cols-2 gap-2">
            <input type="number" pInputText [(ngModel)]="schemeForm.maxCapAmount" placeholder="Max Cap (optional)" />
            <input pInputText [(ngModel)]="schemeForm.sponsorName" placeholder="Sponsor Name (optional)" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="schemeModalOpen = false" />
            <p-button label="Save Scheme" icon="pi pi-check" (onClick)="saveScheme()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="assignModalOpen" header="Assign Fee Structure to Student" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="students()" optionLabel="fullName" optionValue="id" [(ngModel)]="assignForm.studentId" placeholder="Student *" styleClass="w-full" [filter]="true" />
          <p-select [options]="structures()" optionLabel="name" optionValue="id" [(ngModel)]="assignForm.feeStructureId" placeholder="Fee Structure *" styleClass="w-full" />
          <p-select [options]="installmentPlans()" optionLabel="name" optionValue="id" [(ngModel)]="assignForm.installmentPlanTemplateId" placeholder="Installment Plan" [showClear]="true" styleClass="w-full" />
          <p-select [options]="schemes()" optionLabel="name" optionValue="id" [(ngModel)]="assignForm.concessionSchemeId" placeholder="Initial Scholarship / Concession" [showClear]="true" styleClass="w-full" />
          <textarea pTextarea rows="2" [(ngModel)]="assignForm.notes" placeholder="Billing notes..." class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="assignModalOpen = false" />
            <p-button label="Assign & Generate Invoice" icon="pi pi-check" (onClick)="saveAssignment()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="batchModalOpen" header="Batch Assign Fee to Course Cohort" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="structures()" optionLabel="name" optionValue="id" [(ngModel)]="batchForm.feeStructureId" placeholder="Fee Structure *" styleClass="w-full" />
          <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="batchForm.courseId" placeholder="Course *" styleClass="w-full" />
          <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="batchForm.semesterId" placeholder="Semester (optional)" [showClear]="true" styleClass="w-full" />
          <p-select [options]="installmentPlans()" optionLabel="name" optionValue="id" [(ngModel)]="batchForm.installmentPlanTemplateId" placeholder="Installment Plan" [showClear]="true" styleClass="w-full" />
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="batchModalOpen = false" />
            <p-button label="Batch Assign" icon="pi pi-users" (onClick)="runBatchAssign()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="awardModalOpen" header="Award Concession / Scholarship" [modal]="true" [style]="{ width: '26rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="schemes()" optionLabel="name" optionValue="id" [(ngModel)]="awardForm.schemeId" placeholder="Select Scheme *" styleClass="w-full" />
          <textarea pTextarea rows="2" [(ngModel)]="awardForm.justification" placeholder="Award justification..." class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="awardModalOpen = false" />
            <p-button label="Apply Concession" icon="pi pi-gift" (onClick)="confirmAwardConcession()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class FeeConfigurationPage implements OnInit {
  private readonly api = inject(FinanceApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly studentsApi = inject(StudentsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notify = inject(NotificationService);

  protected activeTab = 'structures';
  protected readonly taxes = signal<TaxConfiguration[]>([]);
  protected readonly structures = signal<FeeStructure[]>([]);
  protected readonly installmentPlans = signal<InstallmentPlanTemplate[]>([]);
  protected readonly schemes = signal<ConcessionScholarshipScheme[]>([]);
  protected readonly assignments = signal<StudentFeeAssignment[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly students = signal<StudentListItem[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected taxModalOpen = false;
  protected structureModalOpen = false;
  protected planModalOpen = false;
  protected schemeModalOpen = false;
  protected assignModalOpen = false;
  protected batchModalOpen = false;
  protected awardModalOpen = false;
  protected selectedAssignmentId = '';

  protected readonly taxModes: TaxCalculationMode[] = ['Exclusive', 'Inclusive'];
  protected readonly componentCategories: FeeComponentCategory[] = [
    'Tuition', 'Laboratory', 'Library', 'Examination', 'Hostel', 'Transport', 'Development', 'Registration', 'Other'
  ];
  protected readonly concessionKinds: ConcessionOrScholarshipKind[] = ['Scholarship', 'Concession', 'Grant', 'Waiver'];
  protected readonly discountTypes: DiscountType[] = ['Percentage', 'FixedAmount'];

  protected taxForm = {
    code: '',
    name: '',
    ratePercent: 18,
    calculationMode: 'Exclusive' as TaxCalculationMode,
    registrationNumber: '',
    isDefault: false
  };

  protected structureForm = {
    code: '',
    name: '',
    courseId: null as string | null,
    academicYearId: null as string | null,
    semesterId: null as string | null,
    currencyCode: 'INR',
    dueDaysAfterAssignment: 30,
    lateFeeGraceDays: 5,
    lateFeeRuleType: 'FlatOnce' as LateFeeRuleType,
    lateFeeValue: 500,
    lines: [
      { componentCode: 'TUI', componentName: 'Tuition Fee', category: 'Tuition' as FeeComponentCategory, amount: 25000, taxConfigurationId: null as string | null, isOptional: false, displayOrder: 1 }
    ] as FeeStructureLineInput[]
  };

  protected planForm = {
    code: '',
    name: '',
    installmentCount: 2,
    intervalDays: 45,
    splitPercentagesCsv: '50,50',
    isDefault: false
  };

  protected schemeForm = {
    code: '',
    name: '',
    kind: 'Scholarship' as ConcessionOrScholarshipKind,
    discountType: 'Percentage' as DiscountType,
    discountValue: 25,
    maxCapAmount: null as number | null,
    sponsorName: ''
  };

  protected assignForm = {
    studentId: '',
    feeStructureId: '',
    installmentPlanTemplateId: null as string | null,
    concessionSchemeId: null as string | null,
    notes: ''
  };

  protected batchForm = {
    feeStructureId: '',
    courseId: '',
    semesterId: null as string | null,
    installmentPlanTemplateId: null as string | null
  };

  protected awardForm = {
    schemeId: '',
    justification: ''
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
      const [tx, fs, ip, cs, asg, crs, ay, sem, stu] = await Promise.all([
        firstValueFrom(this.api.getTaxes(collegeId)),
        firstValueFrom(this.api.getFeeStructures(collegeId)),
        firstValueFrom(this.api.getInstallmentPlans(collegeId)),
        firstValueFrom(this.api.getConcessionSchemes(collegeId)),
        firstValueFrom(this.api.getAssignments(collegeId)),
        firstValueFrom(this.adminApi.getCourses({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.studentsApi.getStudents({ collegeId, pageNumber: 1, pageSize: 100 }))
      ]);

      this.taxes.set(tx);
      this.structures.set(fs);
      this.installmentPlans.set(ip);
      this.schemes.set(cs);
      this.assignments.set(asg);
      this.courses.set(crs.items);
      this.academicYears.set(ay.items);
      this.semesters.set(sem.items);
      this.students.set(stu.items);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected addStructureLine(): void {
    this.structureForm.lines.push({
      componentCode: `FEE${this.structureForm.lines.length + 1}`,
      componentName: 'Additional Fee',
      category: 'Other',
      amount: 100,
      taxConfigurationId: null,
      isOptional: false,
      displayOrder: this.structureForm.lines.length + 1
    });
  }

  async saveTax(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertTax({
        collegeId: this.context.selectedCollegeId(),
        code: this.taxForm.code,
        name: this.taxForm.name,
        ratePercent: Number(this.taxForm.ratePercent),
        calculationMode: this.taxForm.calculationMode,
        registrationNumber: this.taxForm.registrationNumber || null,
        isDefault: this.taxForm.isDefault,
        isActive: true
      }));
      this.taxModalOpen = false;
      this.notify.success('Tax rule saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not save tax rule', parseApiError(err).detail);
    }
  }

  async saveStructure(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertFeeStructure({
        collegeId: this.context.selectedCollegeId(),
        code: this.structureForm.code,
        name: this.structureForm.name,
        courseId: this.structureForm.courseId,
        academicYearId: this.structureForm.academicYearId,
        semesterId: this.structureForm.semesterId,
        currencyCode: this.structureForm.currencyCode,
        dueDaysAfterAssignment: Number(this.structureForm.dueDaysAfterAssignment),
        lateFeeGraceDays: Number(this.structureForm.lateFeeGraceDays),
        lateFeeRuleType: this.structureForm.lateFeeRuleType,
        lateFeeValue: Number(this.structureForm.lateFeeValue),
        isActive: true,
        lines: this.structureForm.lines.map((l, idx) => ({ ...l, amount: Number(l.amount), displayOrder: idx + 1 }))
      }));
      this.structureModalOpen = false;
      this.notify.success('Fee structure saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not save fee structure', parseApiError(err).detail);
    }
  }

  async savePlan(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertInstallmentPlan({
        collegeId: this.context.selectedCollegeId(),
        code: this.planForm.code,
        name: this.planForm.name,
        installmentCount: Number(this.planForm.installmentCount),
        intervalDays: Number(this.planForm.intervalDays),
        splitPercentagesCsv: this.planForm.splitPercentagesCsv,
        isDefault: this.planForm.isDefault,
        isActive: true
      }));
      this.planModalOpen = false;
      this.notify.success('Installment plan saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not save installment plan', parseApiError(err).detail);
    }
  }

  async saveScheme(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertConcessionScheme({
        collegeId: this.context.selectedCollegeId(),
        code: this.schemeForm.code,
        name: this.schemeForm.name,
        kind: this.schemeForm.kind,
        discountType: this.schemeForm.discountType,
        discountValue: Number(this.schemeForm.discountValue),
        maxCapAmount: this.schemeForm.maxCapAmount ? Number(this.schemeForm.maxCapAmount) : null,
        sponsorName: this.schemeForm.sponsorName || null,
        requiresApproval: false,
        isActive: true
      }));
      this.schemeModalOpen = false;
      this.notify.success('Concession / scholarship scheme saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not save scheme', parseApiError(err).detail);
    }
  }

  async saveAssignment(): Promise<void> {
    try {
      await firstValueFrom(this.api.assignFee({
        collegeId: this.context.selectedCollegeId(),
        studentId: this.assignForm.studentId,
        feeStructureId: this.assignForm.feeStructureId,
        installmentPlanTemplateId: this.assignForm.installmentPlanTemplateId,
        concessionSchemeId: this.assignForm.concessionSchemeId,
        notes: this.assignForm.notes || null
      }));
      this.assignModalOpen = false;
      this.notify.success('Fee assigned & invoice generated');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Fee assignment failed', parseApiError(err).detail);
    }
  }

  async runBatchAssign(): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.batchAssignCourseFee({
        collegeId: this.context.selectedCollegeId(),
        feeStructureId: this.batchForm.feeStructureId,
        courseId: this.batchForm.courseId,
        semesterId: this.batchForm.semesterId,
        installmentPlanTemplateId: this.batchForm.installmentPlanTemplateId
      }));
      this.batchModalOpen = false;
      this.notify.success('Batch assignment complete', `Assigned ${res.assignedCount} student invoices (${res.skippedExistingCount} skipped).`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Batch assign failed', parseApiError(err).detail);
    }
  }

  protected openAwardModal(assignmentId: string): void {
    this.selectedAssignmentId = assignmentId;
    this.awardForm = { schemeId: '', justification: '' };
    this.awardModalOpen = true;
  }

  async confirmAwardConcession(): Promise<void> {
    try {
      await firstValueFrom(this.api.awardConcession(this.selectedAssignmentId, {
        collegeId: this.context.selectedCollegeId(),
        schemeId: this.awardForm.schemeId,
        justification: this.awardForm.justification || null
      }));
      this.awardModalOpen = false;
      this.notify.success('Scholarship / concession applied');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not apply concession', parseApiError(err).detail);
    }
  }

  async applyLateFees(): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.applyOverdueLateFees(this.context.selectedCollegeId()));
      this.notify.success('Late fee assessment run', `Updated ${res.invoicesUpdated} of ${res.invoicesEvaluated} overdue invoices.`);
      await this.loadAll();
    } catch (err) {
      this.notify.error('Late fee assessment failed', parseApiError(err).detail);
    }
  }
}
