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
  HrEmployeeDto,
  HrPayrollConfigurationDto,
  HrPayrollRunDto,
  HrPayslipDto,
  HrReimbursementClaimDto,
  PayrollPayFrequency,
  PayrollRunStatus,
  ReimbursementStatus,
  SalaryComponentKind,
  SalaryComponentValueType,
  SalaryStructureDto,
  StatutoryCalculationMethod,
  StatutoryRuleCategory,
  StatutoryRuleDto,
  StatutoryRuleParty,
  StatutoryTaxSlab
} from '@core/hr-placement/hr-placement.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-hr-payroll-page',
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
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="HR • Compensation & Statutory Engine"
        title="Payroll, Statutory Rules, Payslips & Reimbursements"
        subtitle="Configure jurisdiction-agnostic statutory tax/social rules, build salary structures, process monthly payroll runs with LOP & expense sync, and inspect itemized payslips."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canManage()) {
            <p-button label="Add Statutory Rule" icon="pi pi-sliders-h" severity="secondary" [outlined]="true" size="small" (onClick)="openRuleDialog()" />
            <p-button label="Process Payroll" icon="pi pi-play" size="small" (onClick)="openProcessRunDialog()" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && payslips().length === 0 && runs().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Payroll Configuration"
            [value]="(config()?.currencyCode || 'INR') + ' · ' + (config()?.payFrequency || 'Monthly')"
            [hint]="(config()?.standardWorkingDaysPerMonth || 30) + ' working days / month'"
            icon="pi pi-cog"
          />
          <app-metric-card
            label="Active Statutory Rules"
            [value]="'' + activeRulesCount()"
            [hint]="salaryStructures().length + ' salary structures configured'"
            icon="pi pi-shield"
          />
          <app-metric-card
            label="Payroll Runs Processed"
            [value]="'' + runs().length"
            [hint]="payslips().length + ' payslips generated'"
            icon="pi pi-receipt"
          />
          <app-metric-card
            label="Reimbursement Claims"
            [value]="'' + reimbursements().length"
            hint="Approved claims auto-included in payroll"
            icon="pi pi-credit-card"
          />
        </div>

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs">
          <p-tabs value="0">
            <p-tablist>
              <p-tab value="0">Payslips ({{ payslips().length }})</p-tab>
              @if (canReadStaff()) {
                <p-tab value="1">Payroll Runs ({{ runs().length }})</p-tab>
                <p-tab value="2">Statutory Rules ({{ statutoryRules().length }})</p-tab>
                <p-tab value="3">Salary Structures &amp; Config</p-tab>
              }
              <p-tab [value]="canReadStaff() ? '4' : '1'">Reimbursements ({{ reimbursements().length }})</p-tab>
            </p-tablist>

            <p-tabpanels>
              <p-tabpanel value="0">
                <div class="space-y-4 pt-4">
                  @if (payslips().length === 0) {
                    <app-empty-state title="No payslips generated yet" description="Process a payroll run to calculate itemized earnings, deductions, statutory taxes, and net pay." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Payslip #</th>
                            <th class="py-2 pr-4">Employee</th>
                            <th class="py-2 pr-4">Days / LOP</th>
                            <th class="py-2 pr-4 text-right">Gross + Reimb</th>
                            <th class="py-2 pr-4 text-right">Statutory Ded.</th>
                            <th class="py-2 pr-4 text-right">Net Pay</th>
                            <th class="py-2 text-right">Breakdown</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (ps of payslips(); track ps.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ ps.payslipNumber }}</td>
                              <td class="py-3 pr-4 font-medium">{{ ps.employeeName }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ ps.year }}-{{ ps.month }})</span></td>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ ps.payableDays }}d (LOP {{ ps.lopDays }}d)</td>
                              <td class="py-3 pr-4 text-right font-mono-code">{{ ps.grossEarnings + ps.approvedReimbursementsAmount }} {{ ps.currencyCode }}</td>
                              <td class="py-3 pr-4 text-right font-mono-code text-rose-600 dark:text-rose-400">-{{ ps.statutoryDeductions }}</td>
                              <td class="py-3 pr-4 text-right font-mono-code font-semibold">{{ ps.netPay }} {{ ps.currencyCode }}</td>
                              <td class="py-3 text-right">
                                <div class="inline-flex items-center gap-1.5">
                                  <p-button label="View Slip" icon="pi pi-eye" size="small" severity="secondary" [outlined]="true" (onClick)="viewPayslip(ps)" />
                                  <p-button label="Print / PDF" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openPayslip(ps)" />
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

              @if (canReadStaff()) {
                <p-tabpanel value="1">
                  <div class="space-y-4 pt-4">
                    @if (runs().length === 0) {
                      <app-empty-state title="No payroll runs" description="Process a monthly payroll run after onboarding employees and configuring statutory rules." />
                    } @else {
                      <div class="overflow-x-auto">
                        <table class="w-full text-sm text-left border-collapse">
                          <thead>
                            <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                              <th class="py-2 pr-4">Run #</th>
                              <th class="py-2 pr-4">Period</th>
                              <th class="py-2 pr-4 text-right">Employees</th>
                              <th class="py-2 pr-4 text-right">Gross / Net</th>
                              <th class="py-2 pr-4">Status</th>
                              <th class="py-2 text-right">Workflow</th>
                            </tr>
                          </thead>
                          <tbody class="divide-y divide-[var(--border-subtle)]">
                            @for (r of runs(); track r.id) {
                              <tr>
                                <td class="py-3 pr-4 font-mono-code text-xs">{{ r.runNumber }}</td>
                                <td class="py-3 pr-4 font-mono-code">{{ r.year }}-{{ r.month }}</td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ r.totalEmployees }}</td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ r.totalGrossPay }} / <strong>{{ r.totalNetPay }}</strong> {{ r.currencyCode }}</td>
                                <td class="py-3 pr-4"><app-status-badge [label]="r.status" [tone]="runTone(r.status)" /></td>
                                <td class="py-3 text-right">
                                  <div class="flex justify-end gap-1.5">
                                    @if (canApprove() && r.status === 'Processed') {
                                      <p-button label="Approve" size="small" [loading]="submitting()" (onClick)="approveRun(r)" />
                                    }
                                    @if (canApprove() && r.status === 'Approved') {
                                      <p-button label="Mark Paid" size="small" severity="success" [loading]="submitting()" (onClick)="payRun(r)" />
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

                <p-tabpanel value="2">
                  <div class="space-y-4 pt-4">
                    <div class="text-xs text-[var(--text-muted)]">
                      Tenant-configured rules drive payroll deductions and employer contributions without hardcoded regional tax formulas.
                    </div>
                    @if (statutoryRules().length === 0) {
                      <app-empty-state title="No statutory rules defined" description="Define income tax brackets, pension percentages, or flat statutory deductions for your jurisdiction." />
                    } @else {
                      <div class="space-y-2">
                        @for (sr of statutoryRules(); track sr.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex flex-wrap items-center justify-between gap-3">
                            <div>
                              <div class="font-medium text-sm">{{ sr.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ sr.code }})</span></div>
                              <div class="text-xs text-[var(--text-muted)]">
                                {{ sr.category }} &bull; {{ sr.calculationMethod }} &bull; {{ sr.appliesTo }}
                                @if (sr.ratePercent > 0) { &bull; {{ sr.ratePercent }}% }
                                @if (sr.flatAmount > 0) { &bull; Flat {{ sr.flatAmount }} }
                                @if (sr.wageCeiling) { &bull; Ceiling {{ sr.wageCeiling }} }
                              </div>
                            </div>
                            <div class="flex items-center gap-2">
                              <app-status-badge [label]="sr.isActive ? 'Active' : 'Paused'" [tone]="sr.isActive ? 'success' : 'neutral'" />
                              @if (canManage()) {
                                <p-button [label]="sr.isActive ? 'Pause' : 'Enable'" size="small" severity="secondary" [outlined]="true" (onClick)="toggleRule(sr)" />
                              }
                            </div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </p-tabpanel>

                <p-tabpanel value="3">
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                    <div class="space-y-3">
                      <h3 class="text-sm font-semibold m-0">Payroll Cycle Configuration</h3>
                      <div class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-3">
                        <div class="grid grid-cols-2 gap-3">
                          <div>
                            <label for="cfgCurr" class="block text-xs font-medium mb-1">Currency Code</label>
                            <input id="cfgCurr" pInputText class="w-full" [(ngModel)]="configForm.currencyCode" />
                          </div>
                          <div>
                            <label for="cfgFreq" class="block text-xs font-medium mb-1">Pay Frequency</label>
                            <p-select inputId="cfgFreq" class="w-full" [options]="frequencies" optionLabel="label" optionValue="value" [(ngModel)]="configForm.payFrequency" />
                          </div>
                        </div>
                        <div class="grid grid-cols-2 gap-3">
                          <div>
                            <label for="cfgDays" class="block text-xs font-medium mb-1">Standard Days/Month</label>
                            <input id="cfgDays" pInputText type="number" class="w-full" [(ngModel)]="configForm.standardWorkingDaysPerMonth" />
                          </div>
                          <div>
                            <label for="cfgPayDay" class="block text-xs font-medium mb-1">Pay Day (1–28)</label>
                            <input id="cfgPayDay" pInputText type="number" class="w-full" [(ngModel)]="configForm.payDayOfMonth" />
                          </div>
                        </div>
                        <div class="flex items-center gap-2">
                          <p-checkbox inputId="cfgLop" [(ngModel)]="configForm.autoDeductUnpaidLeave" [binary]="true" />
                          <label for="cfgLop" class="text-xs cursor-pointer">Auto-deduct unpaid absences from attendance logs</label>
                        </div>
                        @if (canManage()) {
                          <p-button label="Save Configuration" icon="pi pi-check" size="small" [loading]="submitting()" (onClick)="saveConfig()" />
                        }
                      </div>
                    </div>

                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Salary Structures</h3>
                        @if (canManage()) {
                          <p-button label="New Structure" icon="pi pi-plus" size="small" (onClick)="openStructureDialog()" />
                        }
                      </div>
                      @if (salaryStructures().length === 0) {
                        <app-empty-state title="No salary structures" description="Create reusable earning and deduction structures to assign during onboarding." />
                      } @else {
                        <div class="space-y-2">
                          @for (ss of salaryStructures(); track ss.id) {
                            <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-1">
                              <div class="font-semibold text-sm">{{ ss.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ ss.code }})</span></div>
                              <div>{{ ss.components.length }} configured components</div>
                            </div>
                          }
                        </div>
                      }
                    </div>
                  </div>
                </p-tabpanel>
              }

              <p-tabpanel [value]="canReadStaff() ? '4' : '1'">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    <p-button label="Submit Claim" icon="pi pi-plus" size="small" (onClick)="openClaimDialog()" />
                  </div>
                  @if (reimbursements().length === 0) {
                    <app-empty-state title="No reimbursement claims" description="Expense claims approved here are automatically reimbursed on the next payroll run." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Claim #</th>
                            <th class="py-2 pr-4">Employee &amp; Category</th>
                            <th class="py-2 pr-4 text-right">Amount</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (rc of reimbursements(); track rc.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ rc.claimNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ rc.employeeName }} &bull; {{ rc.category }}</div>
                                <div class="text-xs text-[var(--text-muted)]">{{ rc.expenseDate }} &bull; {{ rc.description }}</div>
                              </td>
                              <td class="py-3 pr-4 text-right font-mono-code">{{ rc.amount }} {{ rc.currencyCode }}</td>
                              <td class="py-3 pr-4"><app-status-badge [label]="rc.status" [tone]="claimTone(rc.status)" /></td>
                              <td class="py-3 text-right">
                                @if (canApprove() && rc.status === 'Submitted') {
                                  <div class="flex justify-end gap-1.5">
                                    <p-button label="Approve" size="small" [loading]="submitting()" (onClick)="reviewClaim(rc, true)" />
                                    <p-button label="Reject" size="small" severity="danger" [text]="true" [loading]="submitting()" (onClick)="reviewClaim(rc, false)" />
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
            </p-tabpanels>
          </p-tabs>
        </section>
      }
    </div>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Add Configurable Statutory Rule" [(visible)]="showRuleDialog" [modal]="true" [style]="{ width: '34rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="srCode" class="block text-xs font-medium mb-1">Rule Code *</label>
            <input id="srCode" pInputText class="w-full" [(ngModel)]="ruleForm.code" placeholder="INC-TAX" />
          </div>
          <div>
            <label for="srCat" class="block text-xs font-medium mb-1">Category</label>
            <p-select inputId="srCat" class="w-full" [options]="ruleCategories" optionLabel="label" optionValue="value" [(ngModel)]="ruleForm.category" />
          </div>
        </div>
        <div>
          <label for="srName" class="block text-xs font-medium mb-1">Rule Name *</label>
          <input id="srName" pInputText class="w-full" [(ngModel)]="ruleForm.name" placeholder="Configurable Income Tax Brackets" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="srMethod" class="block text-xs font-medium mb-1">Calculation Method</label>
            <p-select inputId="srMethod" class="w-full" [options]="calcMethods" optionLabel="label" optionValue="value" [(ngModel)]="ruleForm.calculationMethod" />
          </div>
          <div>
            <label for="srParty" class="block text-xs font-medium mb-1">Applies To</label>
            <p-select inputId="srParty" class="w-full" [options]="ruleParties" optionLabel="label" optionValue="value" [(ngModel)]="ruleForm.appliesTo" />
          </div>
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div>
            <label for="srRate" class="block text-xs font-medium mb-1">Rate %</label>
            <input id="srRate" pInputText type="number" step="0.01" class="w-full" [(ngModel)]="ruleForm.ratePercent" />
          </div>
          <div>
            <label for="srFlat" class="block text-xs font-medium mb-1">Flat Amount</label>
            <input id="srFlat" pInputText type="number" class="w-full" [(ngModel)]="ruleForm.flatAmount" />
          </div>
          <div>
            <label for="srCeil" class="block text-xs font-medium mb-1">Wage Ceiling</label>
            <input id="srCeil" pInputText type="number" class="w-full" [(ngModel)]="ruleForm.wageCeiling" />
          </div>
        </div>
        @if (ruleForm.calculationMethod === 'ProgressiveSlab') {
          <div>
            <label for="srSlabs" class="block text-xs font-medium mb-1">Progressive Annual Brackets JSON</label>
            <textarea id="srSlabs" pTextarea class="w-full font-mono-code text-xs" rows="4" [(ngModel)]="ruleForm.progressiveSlabsJson"></textarea>
          </div>
        }
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showRuleDialog.set(false)" />
          <p-button label="Save Rule" icon="pi pi-check" [loading]="submitting()" (onClick)="submitRule()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Salary Structure" [(visible)]="showStructureDialog" [modal]="true" [style]="{ width: '32rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="ssCode" class="block text-xs font-medium mb-1">Code *</label>
            <input id="ssCode" pInputText class="w-full" [(ngModel)]="structureForm.code" placeholder="FAC-STD" />
          </div>
          <div>
            <label for="ssName" class="block text-xs font-medium mb-1">Name *</label>
            <input id="ssName" pInputText class="w-full" [(ngModel)]="structureForm.name" placeholder="Faculty Standard Pay" />
          </div>
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div>
            <label for="ssCompName" class="block text-xs font-medium mb-1">Allowance Name</label>
            <input id="ssCompName" pInputText class="w-full" [(ngModel)]="structureForm.componentName" placeholder="Housing Allowance" />
          </div>
          <div>
            <label for="ssCompType" class="block text-xs font-medium mb-1">Value Type</label>
            <p-select inputId="ssCompType" class="w-full" [options]="valueTypes" optionLabel="label" optionValue="value" [(ngModel)]="structureForm.valueType" />
          </div>
          <div>
            <label for="ssCompVal" class="block text-xs font-medium mb-1">Value</label>
            <input id="ssCompVal" pInputText type="number" class="w-full" [(ngModel)]="structureForm.value" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showStructureDialog.set(false)" />
          <p-button label="Create Structure" icon="pi pi-check" [loading]="submitting()" (onClick)="submitStructure()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Process Monthly Payroll Run" [(visible)]="showProcessRunDialog" [modal]="true" [style]="{ width: '24rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="prYear" class="block text-xs font-medium mb-1">Year</label>
            <input id="prYear" pInputText type="number" class="w-full" [(ngModel)]="processForm.year" />
          </div>
          <div>
            <label for="prMonth" class="block text-xs font-medium mb-1">Month (1–12)</label>
            <input id="prMonth" pInputText type="number" class="w-full" [(ngModel)]="processForm.month" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showProcessRunDialog.set(false)" />
          <p-button label="Run Payroll" icon="pi pi-play" [loading]="submitting()" (onClick)="submitProcessRun()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Submit Reimbursement Claim" [(visible)]="showClaimDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        @if (canManage()) {
          <div>
            <label for="rcEmp" class="block text-xs font-medium mb-1">Employee</label>
            <p-select inputId="rcEmp" class="w-full" [options]="employeeOptions()" optionLabel="label" optionValue="value" [(ngModel)]="claimForm.employeeId" [filter]="true" />
          </div>
        }
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="rcCat" class="block text-xs font-medium mb-1">Category *</label>
            <input id="rcCat" pInputText class="w-full" [(ngModel)]="claimForm.category" placeholder="Conference Travel" />
          </div>
          <div>
            <label for="rcAmt" class="block text-xs font-medium mb-1">Amount *</label>
            <input id="rcAmt" pInputText type="number" class="w-full" [(ngModel)]="claimForm.amount" />
          </div>
        </div>
        <div>
          <label for="rcDesc" class="block text-xs font-medium mb-1">Description *</label>
          <textarea id="rcDesc" pTextarea class="w-full" rows="2" [(ngModel)]="claimForm.description"></textarea>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showClaimDialog.set(false)" />
          <p-button label="Submit Claim" icon="pi pi-check" [loading]="submitting()" (onClick)="submitClaim()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Itemized Payslip Breakdown" [(visible)]="showPayslipDialog" [modal]="true" [style]="{ width: '32rem' }">
      @if (selectedPayslip(); as ps) {
        <div class="space-y-4 pt-2 text-sm">
          <div class="flex justify-between font-medium border-b border-[var(--border-subtle)] pb-2">
            <span>{{ ps.employeeName }} ({{ ps.employeeCode }})</span>
            <span class="font-mono-code">{{ ps.payslipNumber }}</span>
          </div>
          <div>
            <div class="text-xs uppercase font-semibold text-[var(--text-muted)] mb-1">Earnings</div>
            @for (line of ps.earningsBreakdown; track line.name) {
              <div class="flex justify-between py-0.5"><span>{{ line.name }}</span><span class="font-mono-code">{{ line.amount }}</span></div>
            }
            @if (ps.approvedReimbursementsAmount > 0) {
              <div class="flex justify-between py-0.5 text-emerald-600 dark:text-emerald-400"><span>Approved Reimbursements</span><span class="font-mono-code">+{{ ps.approvedReimbursementsAmount }}</span></div>
            }
          </div>
          @if (ps.statutoryBreakdown.length > 0) {
            <div>
              <div class="text-xs uppercase font-semibold text-[var(--text-muted)] mb-1">Configured Statutory Rules</div>
              @for (st of ps.statutoryBreakdown; track st.code) {
                <div class="flex justify-between py-0.5 text-xs">
                  <span>{{ st.name }} ({{ st.appliesTo }})</span>
                  <span class="font-mono-code">{{ st.amount }}</span>
                </div>
              }
            </div>
          }
          <div class="flex justify-between font-semibold text-base border-t border-[var(--border-subtle)] pt-2">
            <span>Net Pay ({{ ps.payableDays }} payable days)</span>
            <span class="font-mono-code">{{ ps.netPay }} {{ ps.currencyCode }}</span>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Print / Save Official Payslip" icon="pi pi-print" size="small" (onClick)="officialDocs.openPayslip(ps)" />
          </div>
        </div>
      }
    </p-dialog>
  `
})
export class HrPayrollPage implements OnInit {
  private readonly api = inject(HrPlacementApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected readonly config = signal<HrPayrollConfigurationDto | null>(null);
  protected readonly statutoryRules = signal<StatutoryRuleDto[]>([]);
  protected readonly salaryStructures = signal<SalaryStructureDto[]>([]);
  protected readonly runs = signal<HrPayrollRunDto[]>([]);
  protected readonly payslips = signal<HrPayslipDto[]>([]);
  protected readonly reimbursements = signal<HrReimbursementClaimDto[]>([]);
  protected readonly employees = signal<HrEmployeeDto[]>([]);
  protected readonly selectedPayslip = signal<HrPayslipDto | null>(null);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly showRuleDialog = signal(false);
  protected readonly showStructureDialog = signal(false);
  protected readonly showProcessRunDialog = signal(false);
  protected readonly showClaimDialog = signal(false);
  protected readonly showPayslipDialog = signal(false);

  protected readonly frequencies: { label: string; value: PayrollPayFrequency }[] = [
    { label: 'Monthly', value: 'Monthly' },
    { label: 'Bi-Weekly', value: 'BiWeekly' }
  ];
  protected readonly ruleCategories: { label: string; value: StatutoryRuleCategory }[] = [
    { label: 'Income Tax Slab', value: 'IncomeTaxSlab' },
    { label: 'Social Security', value: 'SocialSecurity' },
    { label: 'Pension', value: 'Pension' },
    { label: 'Health Insurance', value: 'HealthInsurance' },
    { label: 'Professional Tax', value: 'ProfessionalTax' },
    { label: 'Other Statutory', value: 'OtherStatutory' }
  ];
  protected readonly calcMethods: { label: string; value: StatutoryCalculationMethod }[] = [
    { label: 'Progressive Slab', value: 'ProgressiveSlab' },
    { label: 'Percentage Of Base', value: 'PercentageOfBase' },
    { label: 'Percentage Of Gross', value: 'PercentageOfGross' },
    { label: 'Flat Amount', value: 'FlatAmount' }
  ];
  protected readonly ruleParties: { label: string; value: StatutoryRuleParty }[] = [
    { label: 'Employee Deduction', value: 'EmployeeDeduction' },
    { label: 'Employer Contribution', value: 'EmployerContribution' }
  ];
  protected readonly valueTypes: { label: string; value: SalaryComponentValueType }[] = [
    { label: 'Percentage Of Base', value: 'PercentageOfBase' },
    { label: 'Fixed Amount', value: 'FixedAmount' }
  ];

  protected configForm = {
    currencyCode: 'INR',
    payFrequency: 'Monthly' as PayrollPayFrequency,
    standardWorkingDaysPerMonth: 30,
    payDayOfMonth: 28,
    autoDeductUnpaidLeave: true
  };
  protected ruleForm = {
    code: '',
    name: '',
    category: 'SocialSecurity' as StatutoryRuleCategory,
    calculationMethod: 'PercentageOfBase' as StatutoryCalculationMethod,
    appliesTo: 'EmployeeDeduction' as StatutoryRuleParty,
    ratePercent: 5,
    flatAmount: 0,
    wageCeiling: '',
    progressiveSlabsJson: '[{"minAnnualAmount":0,"maxAnnualAmount":25000,"ratePercent":0,"flatAddition":0},{"minAnnualAmount":25000,"maxAnnualAmount":null,"ratePercent":10,"flatAddition":0}]'
  };
  protected structureForm = { code: '', name: '', componentName: 'Allowance', valueType: 'PercentageOfBase' as SalaryComponentValueType, value: 25 };
  protected processForm = { year: new Date().getFullYear(), month: new Date().getMonth() + 1 };
  protected claimForm = { employeeId: '', category: 'Travel', expenseDate: new Date().toISOString().slice(0, 10), amount: 150, description: '' };

  protected readonly canReadStaff = () => this.auth.hasPermission('hr.read');
  protected readonly canManage = () => this.auth.hasPermission('hr.manage');
  protected readonly canApprove = () => this.auth.hasPermission('hr.approve');

  protected readonly activeRulesCount = computed(() => this.statutoryRules().filter((r) => r.isActive).length);
  protected readonly employeeOptions = computed(() => this.employees().map((e) => ({ label: `${e.fullName} (${e.employeeCode})`, value: e.id })));

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const slipsPromise = firstValueFrom(this.api.getPayslips(collegeId));
      const claimsPromise = firstValueFrom(this.api.getReimbursements(collegeId));
      if (this.canReadStaff()) {
        const [cfg, rules, structs, runs, slips, claims, emps] = await Promise.all([
          firstValueFrom(this.api.getPayrollConfig(collegeId)),
          firstValueFrom(this.api.getStatutoryRules(collegeId)),
          firstValueFrom(this.api.getSalaryStructures(collegeId)),
          firstValueFrom(this.api.getPayrollRuns(collegeId)),
          slipsPromise,
          claimsPromise,
          firstValueFrom(this.api.getEmployees(collegeId))
        ]);
        this.config.set(cfg);
        this.configForm = {
          currencyCode: cfg.currencyCode,
          payFrequency: cfg.payFrequency,
          standardWorkingDaysPerMonth: cfg.standardWorkingDaysPerMonth,
          payDayOfMonth: cfg.payDayOfMonth,
          autoDeductUnpaidLeave: cfg.autoDeductUnpaidLeave
        };
        this.statutoryRules.set(rules);
        this.salaryStructures.set(structs);
        this.runs.set(runs);
        this.payslips.set(slips);
        this.reimbursements.set(claims);
        this.employees.set(emps);
      } else {
        const [slips, claims] = await Promise.all([slipsPromise, claimsPromise]);
        this.payslips.set(slips);
        this.reimbursements.set(claims);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async saveConfig(): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.upsertPayrollConfig({
          collegeId: this.context.selectedCollegeId(),
          currencyCode: this.configForm.currencyCode.trim() || 'INR',
          payFrequency: this.configForm.payFrequency,
          standardWorkingDaysPerMonth: Number(this.configForm.standardWorkingDaysPerMonth),
          payDayOfMonth: Number(this.configForm.payDayOfMonth),
          autoDeductUnpaidLeave: this.configForm.autoDeductUnpaidLeave
        })
      );
      this.notify.success('Payroll configuration saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openRuleDialog(): void {
    this.showRuleDialog.set(true);
  }

  async submitRule(): Promise<void> {
    if (!this.ruleForm.code.trim() || !this.ruleForm.name.trim()) return;
    let slabs: StatutoryTaxSlab[] | null = null;
    if (this.ruleForm.calculationMethod === 'ProgressiveSlab') {
      try {
        slabs = JSON.parse(this.ruleForm.progressiveSlabsJson) as StatutoryTaxSlab[];
      } catch {
        this.notify.warn('Invalid bracket JSON', 'Provide valid JSON brackets for progressive slab evaluation.');
        return;
      }
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createStatutoryRule({
          collegeId: this.context.selectedCollegeId(),
          code: this.ruleForm.code.trim(),
          name: this.ruleForm.name.trim(),
          category: this.ruleForm.category,
          calculationMethod: this.ruleForm.calculationMethod,
          appliesTo: this.ruleForm.appliesTo,
          ratePercent: Number(this.ruleForm.ratePercent),
          flatAmount: Number(this.ruleForm.flatAmount),
          wageCeiling: this.ruleForm.wageCeiling ? Number(this.ruleForm.wageCeiling) : null,
          minThreshold: null,
          progressiveSlabs: slabs,
          displayOrder: this.statutoryRules().length + 1
        })
      );
      this.showRuleDialog.set(false);
      this.notify.success('Statutory rule saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async toggleRule(sr: StatutoryRuleDto): Promise<void> {
    try {
      await firstValueFrom(this.api.toggleStatutoryRule(sr.id, !sr.isActive, this.context.selectedCollegeId()));
      await this.loadAll();
    } catch (err) {
      this.notify.error('Toggle failed', parseApiError(err).detail);
    }
  }

  openStructureDialog(): void {
    this.structureForm = { code: '', name: '', componentName: 'Allowance', valueType: 'PercentageOfBase', value: 25 };
    this.showStructureDialog.set(true);
  }

  async submitStructure(): Promise<void> {
    if (!this.structureForm.code.trim() || !this.structureForm.name.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createSalaryStructure({
          collegeId: this.context.selectedCollegeId(),
          code: this.structureForm.code.trim(),
          name: this.structureForm.name.trim(),
          description: null,
          components: [
            {
              name: this.structureForm.componentName.trim() || 'Allowance',
              kind: 'Earning' as SalaryComponentKind,
              valueType: this.structureForm.valueType,
              value: Number(this.structureForm.value),
              isTaxable: true,
              displayOrder: 1
            }
          ]
        })
      );
      this.showStructureDialog.set(false);
      this.notify.success('Salary structure created');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Failed to create structure', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openProcessRunDialog(): void {
    this.showProcessRunDialog.set(true);
  }

  async submitProcessRun(): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.processPayrollRun(Number(this.processForm.year), Number(this.processForm.month), this.context.selectedCollegeId())
      );
      this.showProcessRunDialog.set(false);
      this.notify.success('Payroll run processed');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Processing failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async approveRun(r: HrPayrollRunDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.approvePayrollRun(r.id, this.context.selectedCollegeId()));
      this.notify.success('Payroll run approved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Approval failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async payRun(r: HrPayrollRunDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.markPayrollRunPaid(r.id, this.context.selectedCollegeId()));
      this.notify.success('Payroll run marked Paid');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Update failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  viewPayslip(ps: HrPayslipDto): void {
    this.selectedPayslip.set(ps);
    this.showPayslipDialog.set(true);
  }

  openClaimDialog(): void {
    this.claimForm = {
      employeeId: this.employees()[0]?.id ?? '',
      category: 'Travel',
      expenseDate: new Date().toISOString().slice(0, 10),
      amount: 150,
      description: ''
    };
    this.showClaimDialog.set(true);
  }

  async submitClaim(): Promise<void> {
    if (!this.claimForm.description.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createReimbursement({
          collegeId: this.context.selectedCollegeId(),
          employeeId: this.claimForm.employeeId || null,
          category: this.claimForm.category.trim() || 'Travel',
          expenseDate: this.claimForm.expenseDate,
          amount: Number(this.claimForm.amount),
          description: this.claimForm.description.trim()
        })
      );
      this.showClaimDialog.set(false);
      this.notify.success('Reimbursement claim submitted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Submission failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async reviewClaim(rc: HrReimbursementClaimDto, approve: boolean): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.reviewReimbursement(rc.id, approve, null, this.context.selectedCollegeId()));
      this.notify.success(approve ? 'Claim approved' : 'Claim rejected');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Review failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  protected runTone(s: PayrollRunStatus): BadgeTone {
    switch (s) {
      case 'Paid': return 'success';
      case 'Approved': return 'info';
      case 'Processed': return 'warning';
      case 'Draft': return 'neutral';
    }
  }

  protected claimTone(s: ReimbursementStatus): BadgeTone {
    switch (s) {
      case 'Reimbursed':
      case 'Approved': return 'success';
      case 'Submitted': return 'info';
      case 'Rejected': return 'danger';
    }
  }
}
