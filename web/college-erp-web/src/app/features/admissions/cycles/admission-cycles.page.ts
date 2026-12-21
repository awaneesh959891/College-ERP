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
import { CheckboxModule } from 'primeng/checkbox';
import { TextareaModule } from 'primeng/textarea';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AcademicYear, Branch, Course } from '@core/admin/admin.models';
import { AdmissionsApiService } from '@core/admissions/admissions-api.service';
import {
  ACCEPTED_FILE_TYPE_PRESETS,
  STANDARD_DOCUMENT_CHECKLIST,
  SUGGESTED_DROPDOWN_PRESETS,
  SuggestedDropdownPreset
} from '@core/admissions/admission-form-presets';
import {
  AdmissionCycle,
  AdmissionFormFieldSpec,
  AdmissionQuotaRule,
  AdmissionRequiredDocumentSpec,
  AdmissionStage,
  AdmissionWorkflowStageConfig,
  ReservationCategory
} from '@core/admissions/admissions.models';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ConfirmDialogService } from '@core/services/confirm-dialog.service';
import { NotificationService } from '@core/services/notification.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { DataTableColumn, DataTableComponent } from '@shared/ui/data-table/data-table.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

type CycleTab = 'cycles' | 'forms' | 'quotas';

@Component({
  selector: 'app-admission-cycles-page',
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
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        title="Admission Cycles, Configurable Forms & Reservation Quotas"
        subtitle="Configure admission cycles, announcements, custom stage workflows, dynamic form fields, and category seat quotas."
      />

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
          <p-tab value="cycles">Cycles & Workflows</p-tab>
          <p-tab value="forms">Configurable Form Builder</p-tab>
          <p-tab value="quotas">Reservation & Seat Quotas</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- Cycles -->
          <p-tabpanel value="cycles">
            <div class="pt-4">
              <app-data-table
                title="Admission Cycles & Announcements"
                subtitle="Published cycles appear automatically on the college's public admission portal"
                [columns]="cycleColumns"
                [rows]="asRecordRows(cycles())"
                [loading]="loading()"
                searchPlaceholder="Filter cycles..."
              >
                <div table-actions>
                  @if (canManage()) {
                    <p-button label="New Admission Cycle" icon="pi pi-plus" size="small" (onClick)="openCycleDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td>
                    <div class="font-medium">{{ row.title }}</div>
                    <div class="text-xs text-[var(--text-muted)]">{{ row.academicYearName }} · Prefix {{ row.studentIdPrefix }}</div>
                  </td>
                  <td>{{ row.startDate }} to {{ row.endDate }}</td>
                  <td>{{ row.currencyCode }} {{ row.applicationFeeAmount }} / {{ row.admissionFeeAmount }}</td>
                  <td>{{ row.applicationCount }}</td>
                  <td>
                    <app-status-badge [label]="row.isPublished ? 'Published' : 'Draft'" [tone]="row.isPublished ? 'success' : 'neutral'" />
                  </td>
                  <td class="text-right">
                    @if (canManage()) {
                      <div class="inline-flex gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.title" (onClick)="openCycleDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.title" (onClick)="deleteCycle(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Form Configurator -->
          <p-tabpanel value="forms">
            <div class="pt-4 space-y-5">
              <section class="surface-card p-5 space-y-4">
                <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
                  <div>
                    <h2 class="text-base font-semibold m-0">Configurable Application Form & Required Documents</h2>
                    <p class="text-xs text-[var(--text-secondary)] m-0">Customize additional applicant questions and document checklist per cycle.</p>
                  </div>
                  <div class="flex items-center gap-2">
                    <label for="fc-cycle" class="text-xs font-medium">Cycle:</label>
                    <p-select
                      inputId="fc-cycle"
                      [options]="cycles()"
                      optionLabel="title"
                      optionValue="id"
                      [(ngModel)]="formCycleId"
                      (ngModelChange)="loadFormForCycle()"
                      styleClass="w-56 text-xs"
                    />
                    @if (canManage()) {
                      <p-button label="Save Form Config" icon="pi pi-save" size="small" [loading]="saving()" (onClick)="saveFormConfig()" />
                    }
                  </div>
                </div>

                <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div class="space-y-1.5">
                    <label for="fc-name" class="block text-xs font-medium">Form Title</label>
                    <input id="fc-name" type="text" pInputText [(ngModel)]="formCfg.name" class="w-full" />
                  </div>
                  <div class="space-y-1.5">
                    <label for="fc-instr" class="block text-xs font-medium">Applicant Instructions</label>
                    <input id="fc-instr" type="text" pInputText [(ngModel)]="formCfg.instructions" class="w-full" />
                  </div>
                </div>

                <!-- Dynamic Custom Fields & Dropdowns -->
                <div class="space-y-3 pt-2">
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <h3 class="text-sm font-semibold m-0">Custom Form Fields &amp; Dropdowns</h3>
                      <p class="text-[11px] text-[var(--text-muted)] m-0">
                        Add text, date, number, textarea, or configurable dropdown (select) fields. Click a preset below for one-click setup.
                      </p>
                    </div>
                    @if (canManage()) {
                      <div class="flex flex-wrap items-center gap-1.5">
                        <p-button label="Add Dropdown" icon="pi pi-chevron-circle-down" severity="secondary" [outlined]="true" size="small" (onClick)="addDropdownField()" />
                        <p-button label="Add Field" icon="pi pi-plus" [text]="true" size="small" (onClick)="addFormField()" />
                      </div>
                    }
                  </div>

                  @if (canManage()) {
                    <div class="flex flex-wrap items-center gap-1.5 rounded-xl bg-[var(--surface-muted)]/60 border border-[var(--border-subtle)] px-3 py-2">
                      <span class="text-[11px] font-semibold uppercase tracking-wider text-[var(--text-muted)] mr-1">Suggested Dropdowns:</span>
                      @for (preset of dropdownPresets; track preset.id) {
                        <p-button
                          [label]="'+ ' + preset.label"
                          size="small"
                          severity="secondary"
                          [outlined]="true"
                          (onClick)="addSuggestedDropdown(preset)"
                        />
                      }
                    </div>
                  }

                  @for (f of formCfg.fields; track $index) {
                    <div class="border border-[var(--border-subtle)] rounded-xl p-3 space-y-2.5 bg-[var(--surface-card)]">
                      <div class="grid grid-cols-1 sm:grid-cols-5 gap-2 items-center">
                        <div>
                          <label [for]="'ff-key-' + $index" class="sr-only">Field Key</label>
                          <input [id]="'ff-key-' + $index" type="text" pInputText [(ngModel)]="f.key" placeholder="field_key" class="w-full text-xs font-mono-code" />
                        </div>
                        <div class="sm:col-span-2">
                          <label [for]="'ff-lbl-' + $index" class="sr-only">Field Label</label>
                          <input [id]="'ff-lbl-' + $index" type="text" pInputText [(ngModel)]="f.label" placeholder="Field Label" class="w-full text-xs" />
                        </div>
                        <div>
                          <label [for]="'ff-type-' + $index" class="sr-only">Field Type</label>
                          <p-select
                            [inputId]="'ff-type-' + $index"
                            [options]="fieldTypes"
                            optionLabel="label"
                            optionValue="value"
                            [(ngModel)]="f.fieldType"
                            (ngModelChange)="onFieldTypeChanged(f, $event)"
                            styleClass="w-full text-xs"
                          />
                        </div>
                        <div class="flex items-center justify-between gap-2">
                          <div class="flex items-center gap-1.5">
                            <p-checkbox [inputId]="'ff-req-' + $index" [(ngModel)]="f.required" [binary]="true" />
                            <label [for]="'ff-req-' + $index" class="text-xs">Required</label>
                          </div>
                          <p-button icon="pi pi-times" severity="danger" [text]="true" size="small" ariaLabel="Remove field" (onClick)="formCfg.fields.splice($index, 1)" />
                        </div>
                      </div>

                      @if (f.fieldType === 'select') {
                        <div class="rounded-lg bg-[var(--surface-subtle)] border border-[var(--border-subtle)] p-2.5 space-y-2">
                          <div class="grid grid-cols-1 md:grid-cols-3 gap-2 items-center">
                            <div class="md:col-span-2">
                              <label [for]="'ff-opts-' + $index" class="block text-[11px] font-medium text-[var(--text-secondary)] mb-1">
                                Dropdown Options (comma-separated)
                              </label>
                              <input
                                [id]="'ff-opts-' + $index"
                                type="text"
                                pInputText
                                [ngModel]="getFieldOptionsText(f)"
                                (ngModelChange)="setFieldOptionsText(f, $event)"
                                placeholder="Option 1, Option 2, Option 3"
                                class="w-full text-xs"
                              />
                            </div>
                            <div>
                              <label [for]="'ff-preset-' + $index" class="block text-[11px] font-medium text-[var(--text-secondary)] mb-1">
                                Apply Suggested Options
                              </label>
                              <p-select
                                [inputId]="'ff-preset-' + $index"
                                [options]="dropdownPresetSelectOptions"
                                optionLabel="label"
                                optionValue="value"
                                [ngModel]="null"
                                (ngModelChange)="applyPresetToField(f, $event)"
                                placeholder="Choose preset..."
                                styleClass="w-full text-xs"
                              />
                            </div>
                          </div>
                          @if (f.options?.length) {
                            <div class="flex flex-wrap gap-1.5">
                              @for (opt of f.options!; track $index; let optIdx = $index) {
                                <span class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[11px] font-medium bg-[var(--surface-active)] text-[var(--text-brand)] border border-[var(--border-subtle)]">
                                  {{ opt }}
                                  <button
                                    type="button"
                                    class="border-0 bg-transparent text-current cursor-pointer p-0 leading-none opacity-75 hover:opacity-100"
                                    aria-label="Remove option"
                                    (click)="removeOptionAt(f, optIdx)"
                                  >&times;</button>
                                </span>
                              }
                            </div>
                          }
                        </div>
                      }
                    </div>
                  }
                </div>

                <!-- Required Documents -->
                <div class="space-y-3 pt-3 border-t border-[var(--border-subtle)]">
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <h3 class="text-sm font-semibold m-0">Document Checklist ({{ formCfg.requiredDocuments.length }})</h3>
                      <p class="text-[11px] text-[var(--text-muted)] m-0">
                        Pick from standard documents (DOC_001–DOC_014), load the full 14-item checklist, or add custom documents.
                      </p>
                    </div>
                    @if (canManage()) {
                      <div class="flex flex-wrap items-center gap-2">
                        <p-select
                          [options]="standardDocSelectOptions"
                          optionLabel="label"
                          optionValue="code"
                          [(ngModel)]="selectedPresetDocCode"
                          placeholder="Select preset document..."
                          styleClass="w-56 text-xs"
                        />
                        <p-button label="Add Preset" icon="pi pi-plus-circle" severity="secondary" [outlined]="true" size="small" [disabled]="!selectedPresetDocCode" (onClick)="addSelectedPresetDoc()" />
                        <p-button label="Load All 14 Standard Docs" icon="pi pi-list-check" severity="secondary" [outlined]="true" size="small" (onClick)="loadStandardChecklist()" />
                        <p-button label="Add Document" icon="pi pi-plus" [text]="true" size="small" (onClick)="addRequiredDoc()" />
                      </div>
                    }
                  </div>
                  @for (d of formCfg.requiredDocuments; track $index) {
                    <div class="grid grid-cols-1 sm:grid-cols-5 gap-2 items-center border border-[var(--border-subtle)] rounded-lg p-2.5">
                      <div>
                        <label [for]="'rd-code-' + $index" class="sr-only">Doc Code</label>
                        <input [id]="'rd-code-' + $index" type="text" pInputText [(ngModel)]="d.code" placeholder="DOC_001" class="w-full text-xs font-mono-code" />
                      </div>
                      <div class="sm:col-span-2">
                        <label [for]="'rd-name-' + $index" class="sr-only">Doc Name</label>
                        <input [id]="'rd-name-' + $index" type="text" pInputText [(ngModel)]="d.name" placeholder="Class 10 Marksheet" class="w-full text-xs" />
                      </div>
                      <div>
                        <label [for]="'rd-ext-' + $index" class="sr-only">Accepted Types</label>
                        <p-select
                          [inputId]="'rd-ext-' + $index"
                          [options]="acceptedTypePresets"
                          [(ngModel)]="d.acceptedTypes"
                          [editable]="true"
                          placeholder="PDF,JPG,PNG"
                          styleClass="w-full text-xs"
                        />
                      </div>
                      <div class="flex items-center justify-between gap-2">
                        <div class="flex items-center gap-1.5">
                          <p-checkbox [inputId]="'rd-req-' + $index" [(ngModel)]="d.required" [binary]="true" />
                          <label [for]="'rd-req-' + $index" class="text-xs">Required</label>
                        </div>
                        <p-button icon="pi pi-times" severity="danger" [text]="true" size="small" ariaLabel="Remove document" (onClick)="formCfg.requiredDocuments.splice($index, 1)" />
                      </div>
                    </div>
                  }
                </div>
              </section>
            </div>
          </p-tabpanel>

          <!-- Quotas -->
          <p-tabpanel value="quotas">
            <div class="pt-4">
              <app-data-table
                title="Reservation & Category Quota Rules"
                subtitle="Configure seat capacity, reservation percentages, and eligibility thresholds"
                [columns]="quotaColumns"
                [rows]="asRecordRows(quotas())"
                [loading]="loading()"
                searchPlaceholder="Filter quotas..."
              >
                <div table-actions>
                  @if (canManage()) {
                    <p-button label="New Quota Rule" icon="pi pi-plus" size="small" (onClick)="openQuotaDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td>{{ row.admissionCycleTitle }}</td>
                  <td class="font-medium">
                    {{ row.courseName }}{{ row.branchName ? ' · ' + row.branchName : '' }}
                  </td>
                  <td><app-status-badge [label]="row.category" tone="info" /></td>
                  <td>{{ row.occupiedSeats }} / {{ row.totalSeats }} seats ({{ row.reservedPercentage }}%)</td>
                  <td>Min {{ row.minimumQualificationPercentage }}% · Ent {{ row.minimumEntranceScore }}</td>
                  <td class="text-right">
                    @if (canManage()) {
                      <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" ariaLabel="Delete quota rule" (onClick)="deleteQuota(row)" />
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>

      <!-- Cycle Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="cycleDrawerOpen()"
        (visibleChange)="cycleDrawerOpen.set($event)"
        position="right"
        [header]="editingCycleId() ? 'Edit Admission Cycle' : 'Create Admission Cycle'"
        styleClass="w-full sm:w-[36rem]"
      >
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="cy-ay" class="block text-sm font-medium">Academic Year</label>
              <p-select inputId="cy-ay" [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="cycleForm.academicYearId" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cy-code" class="block text-sm font-medium">Cycle Code</label>
              <input id="cy-code" type="text" pInputText [(ngModel)]="cycleForm.code" [disabled]="!!editingCycleId()" placeholder="ADM2026" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="cy-title" class="block text-sm font-medium">Cycle Title / Announcement Header</label>
            <input id="cy-title" type="text" pInputText [(ngModel)]="cycleForm.title" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="cy-summary" class="block text-sm font-medium">Announcement Summary</label>
            <textarea id="cy-summary" pTextarea rows="2" [(ngModel)]="cycleForm.announcementSummary" class="w-full"></textarea>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="cy-start" class="block text-sm font-medium">Open Date</label>
              <input id="cy-start" type="date" pInputText [(ngModel)]="cycleForm.startDate" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cy-end" class="block text-sm font-medium">Close Date</label>
              <input id="cy-end" type="date" pInputText [(ngModel)]="cycleForm.endDate" class="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-3 gap-2">
            <div class="space-y-1.5">
              <label for="cy-appfee" class="block text-xs font-medium">App Fee</label>
              <p-inputNumber inputId="cy-appfee" [(ngModel)]="cycleForm.applicationFeeAmount" [min]="0" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cy-admfee" class="block text-xs font-medium">Admission Fee</label>
              <p-inputNumber inputId="cy-admfee" [(ngModel)]="cycleForm.admissionFeeAmount" [min]="0" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cy-curr" class="block text-xs font-medium">Currency</label>
              <input id="cy-curr" type="text" pInputText [(ngModel)]="cycleForm.currencyCode" class="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="cy-minpct" class="block text-sm font-medium">Default Min %</label>
              <p-inputNumber inputId="cy-minpct" [(ngModel)]="cycleForm.defaultMinimumPercentage" [min]="0" [max]="100" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="cy-prefix" class="block text-sm font-medium">Student ID Prefix</label>
              <input id="cy-prefix" type="text" pInputText [(ngModel)]="cycleForm.studentIdPrefix" placeholder="STU" class="w-full" />
            </div>
          </div>

          <div class="flex flex-wrap gap-4 pt-1">
            <div class="flex items-center gap-2">
              <p-checkbox inputId="cy-exam" [(ngModel)]="cycleForm.requiresEntranceExam" [binary]="true" />
              <label for="cy-exam" class="text-xs font-medium">Requires Entrance Exam</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="cy-couns" [(ngModel)]="cycleForm.requiresCounseling" [binary]="true" />
              <label for="cy-couns" class="text-xs font-medium">Requires Counseling</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="cy-pub" [(ngModel)]="cycleForm.isPublished" [binary]="true" />
              <label for="cy-pub" class="text-xs font-medium">Publish on Portal</label>
            </div>
          </div>

          <!-- Configurable College Workflow Stages -->
          <div class="space-y-2 pt-2 border-t border-[var(--border-subtle)]">
            <div class="text-xs font-semibold uppercase text-[var(--text-muted)]">Configured Admission Workflow Stages</div>
            @for (st of cycleForm.workflowStages; track st.stage) {
              <div class="grid grid-cols-3 gap-2 items-center text-xs">
                <span class="font-medium">{{ st.order }}. {{ st.stage }}</span>
                <div>
                  <label [for]="'wf-lbl-' + st.stage" class="sr-only">Stage label</label>
                  <input [id]="'wf-lbl-' + st.stage" type="text" pInputText [(ngModel)]="st.label" class="w-full text-xs" />
                </div>
                <div class="flex items-center gap-1.5">
                  <p-checkbox [inputId]="'wf-req-' + st.stage" [(ngModel)]="st.isRequired" [binary]="true" />
                  <label [for]="'wf-req-' + st.stage">Required</label>
                </div>
              </div>
            }
          </div>

          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="cycleDrawerOpen.set(false)" />
            <p-button label="Save Cycle" [loading]="saving()" (onClick)="saveCycle()" />
          </div>
        </div>
      </p-drawer>

      <!-- Quota Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="quotaDrawerOpen()"
        (visibleChange)="quotaDrawerOpen.set($event)"
        position="right"
        header="Create Reservation Quota Rule"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="qr-cycle" class="block text-sm font-medium">Admission Cycle</label>
            <p-select inputId="qr-cycle" [options]="cycles()" optionLabel="title" optionValue="id" [(ngModel)]="quotaForm.admissionCycleId" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="qr-course" class="block text-sm font-medium">Course</label>
              <p-select inputId="qr-course" [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="quotaForm.courseId" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="qr-branch" class="block text-sm font-medium">Branch (optional)</label>
              <p-select inputId="qr-branch" [options]="branches()" optionLabel="name" optionValue="id" [(ngModel)]="quotaForm.branchId" [showClear]="true" styleClass="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="qr-cat" class="block text-sm font-medium">Category</label>
              <p-select inputId="qr-cat" [options]="categories" [(ngModel)]="quotaForm.category" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="qr-seats" class="block text-sm font-medium">Total Seats</label>
              <p-inputNumber inputId="qr-seats" [(ngModel)]="quotaForm.totalSeats" [min]="0" styleClass="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-3 gap-2">
            <div class="space-y-1.5">
              <label for="qr-pct" class="block text-xs font-medium">Reserved %</label>
              <p-inputNumber inputId="qr-pct" [(ngModel)]="quotaForm.reservedPercentage" [min]="0" [max]="100" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="qr-qual" class="block text-xs font-medium">Min Qual %</label>
              <p-inputNumber inputId="qr-qual" [(ngModel)]="quotaForm.minimumQualificationPercentage" [min]="0" [max]="100" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="qr-ent" class="block text-xs font-medium">Min Entrance</label>
              <p-inputNumber inputId="qr-ent" [(ngModel)]="quotaForm.minimumEntranceScore" [min]="0" styleClass="w-full" />
            </div>
          </div>

          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="quotaDrawerOpen.set(false)" />
            <p-button label="Save Rule" [loading]="saving()" (onClick)="saveQuota()" />
          </div>
        </div>
      </p-drawer>
    </div>
  `
})
export class AdmissionCyclesPage implements OnInit {
  private readonly admissionsApi = inject(AdmissionsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly confirm = inject(ConfirmDialogService);

  protected readonly activeTab = signal<CycleTab>('cycles');
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);

  protected readonly cycles = signal<AdmissionCycle[]>([]);
  protected readonly quotas = signal<AdmissionQuotaRule[]>([]);
  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected readonly branches = signal<Branch[]>([]);

  protected formCycleId = '';
  protected formCfg = {
    name: 'Standard Undergraduate Application Form',
    instructions: 'Complete all sections accurately and upload readable scans.',
    fields: [
      { key: 'statement_of_purpose', label: 'Statement of Purpose', fieldType: 'textarea', required: false, placeholder: 'Briefly explain your interest' }
    ] as AdmissionFormFieldSpec[],
    requiredDocuments: [
      { code: 'DOC_001', name: 'Class 10 Marksheet', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
      { code: 'DOC_002', name: 'Class 12 Marksheet', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 }
    ] as AdmissionRequiredDocumentSpec[],
    isActive: true
  };
  protected selectedPresetDocCode = 'DOC_001';

  protected readonly cycleDrawerOpen = signal(false);
  protected readonly editingCycleId = signal<string | null>(null);
  protected cycleForm = {
    academicYearId: '',
    code: '',
    title: '',
    announcementSummary: '',
    startDate: '2026-04-01',
    endDate: '2026-08-31',
    applicationFeeAmount: 500,
    admissionFeeAmount: 5000,
    currencyCode: 'INR',
    defaultMinimumPercentage: 60,
    requiresEntranceExam: true,
    requiresCounseling: true,
    workflowStages: [] as AdmissionWorkflowStageConfig[],
    studentIdPrefix: 'STU',
    isPublished: true,
    isActive: true
  };

  protected readonly quotaDrawerOpen = signal(false);
  protected quotaForm = {
    admissionCycleId: '',
    courseId: '',
    branchId: null as string | null,
    category: 'General' as ReservationCategory,
    totalSeats: 30,
    reservedPercentage: 50,
    minimumQualificationPercentage: 60,
    minimumEntranceScore: 40,
    isActive: true
  };

  protected readonly fieldTypes = [
    { label: 'Text', value: 'text' },
    { label: 'Dropdown (Select)', value: 'select' },
    { label: 'Number', value: 'number' },
    { label: 'Date', value: 'date' },
    { label: 'Textarea', value: 'textarea' }
  ];
  protected readonly dropdownPresets = SUGGESTED_DROPDOWN_PRESETS;
  protected readonly dropdownPresetSelectOptions = SUGGESTED_DROPDOWN_PRESETS.map((p) => ({ label: p.label, value: p.id }));
  protected readonly acceptedTypePresets = [...ACCEPTED_FILE_TYPE_PRESETS];
  protected readonly standardDocSelectOptions = STANDARD_DOCUMENT_CHECKLIST.map((d) => ({
    code: d.code,
    label: `${d.code} · ${d.name}${d.required ? ' (Required)' : ' (Optional)'}`
  }));
  protected readonly categories: ReservationCategory[] = ['General', 'OBC', 'SC', 'ST', 'EWS', 'Management', 'NRI', 'PWD'];

  protected readonly cycleColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code' },
    { field: 'title', header: 'Cycle Title' },
    { field: 'startDate', header: 'Window' },
    { field: 'applicationFeeAmount', header: 'App / Adm Fee' },
    { field: 'applicationCount', header: 'Applicants' },
    { field: 'isPublished', header: 'Visibility' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly quotaColumns: DataTableColumn[] = [
    { field: 'admissionCycleTitle', header: 'Cycle' },
    { field: 'courseName', header: 'Course / Branch' },
    { field: 'category', header: 'Category' },
    { field: 'totalSeats', header: 'Seat Usage' },
    { field: 'minimumQualificationPercentage', header: 'Eligibility Threshold' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  protected canManage(): boolean {
    return this.auth.hasPermission('admissions.manage');
  }

  protected asRecordRows<T>(items: T[]): Record<string, unknown>[] {
    return items as unknown as Record<string, unknown>[];
  }

  protected onTabChange(val: string | number | undefined): void {
    if (val) this.activeTab.set(String(val) as CycleTab);
  }

  async onCollegeChanged(): Promise<void> {
    this.loading.set(true);
    const collegeId = this.context.selectedCollegeId();
    try {
      const [cycleList, quotaList, yearsRes, coursesRes, branchesRes] = await Promise.all([
        firstValueFrom(this.admissionsApi.getCycles(collegeId)),
        firstValueFrom(this.admissionsApi.getQuotaRules(collegeId)),
        firstValueFrom(this.adminApi.getAcademicYears({ pageNumber: 1, pageSize: 50, collegeId })),
        firstValueFrom(this.adminApi.getCourses({ pageNumber: 1, pageSize: 100, collegeId })),
        firstValueFrom(this.adminApi.getBranches({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.cycles.set(cycleList);
      this.quotas.set(quotaList);
      this.academicYears.set(yearsRes.items);
      this.courses.set(coursesRes.items);
      this.branches.set(branchesRes.items);
      if (cycleList.length > 0 && !this.formCycleId) {
        this.formCycleId = cycleList[0].id;
        await this.loadFormForCycle();
      }
    } catch (err) {
      this.notifications.error('Load failed', parseApiError(err).detail);
    } finally {
      this.loading.set(false);
    }
  }

  async loadFormForCycle(): Promise<void> {
    if (!this.formCycleId) return;
    try {
      const configs = await firstValueFrom(this.admissionsApi.getFormConfigs(this.context.selectedCollegeId(), this.formCycleId));
      if (configs.length > 0) {
        const cfg = configs[0];
        this.formCfg = {
          name: cfg.name,
          instructions: cfg.instructions ?? '',
          fields: cfg.fields.map((f) => ({ ...f })),
          requiredDocuments: cfg.requiredDocuments.map((d) => ({ ...d })),
          isActive: cfg.isActive
        };
      }
    } catch {
      // keep defaults
    }
  }

  addFormField(): void {
    this.formCfg.fields.push({ key: '', label: '', fieldType: 'text', required: false, placeholder: '', options: null });
  }

  addDropdownField(): void {
    this.formCfg.fields.push({
      key: '',
      label: '',
      fieldType: 'select',
      required: false,
      placeholder: 'Select option',
      options: ['Option 1', 'Option 2']
    });
  }

  addSuggestedDropdown(preset: SuggestedDropdownPreset): void {
    if (this.formCfg.fields.some((f) => f.key.trim().toLowerCase() === preset.key.toLowerCase())) {
      this.notifications.info('Already Added', `"${preset.label}" dropdown (${preset.key}) is already on this form.`);
      return;
    }
    this.formCfg.fields.push({
      key: preset.key,
      label: preset.label,
      fieldType: 'select',
      required: true,
      placeholder: preset.placeholder,
      options: [...preset.options]
    });
    this.notifications.success('Dropdown Added', `${preset.label} added with ${preset.options.length} preset options.`);
  }

  onFieldTypeChanged(field: AdmissionFormFieldSpec, nextType: string): void {
    field.fieldType = nextType;
    if (nextType === 'select' && (!field.options || field.options.length === 0)) {
      field.options = ['Option 1', 'Option 2'];
    }
  }

  getFieldOptionsText(field: AdmissionFormFieldSpec): string {
    return (field.options ?? []).join(', ');
  }

  setFieldOptionsText(field: AdmissionFormFieldSpec, raw: string): void {
    field.options = raw
      .split(',')
      .map((s) => s.trim())
      .filter((s) => s.length > 0);
  }

  removeOptionAt(field: AdmissionFormFieldSpec, index: number): void {
    if (!field.options) return;
    field.options = field.options.filter((_, idx) => idx !== index);
  }

  applyPresetToField(field: AdmissionFormFieldSpec, presetId: SuggestedDropdownPreset['id'] | null): void {
    if (!presetId) return;
    const preset = SUGGESTED_DROPDOWN_PRESETS.find((p) => p.id === presetId);
    if (!preset) return;
    if (!field.key.trim()) field.key = preset.key;
    if (!field.label.trim()) field.label = preset.label;
    field.placeholder = preset.placeholder;
    field.options = [...preset.options];
  }

  addRequiredDoc(): void {
    const nextNum = this.formCfg.requiredDocuments.length + 1;
    const suggestedCode = `DOC_${String(nextNum).padStart(3, '0')}`;
    this.formCfg.requiredDocuments.push({
      code: suggestedCode,
      name: '',
      required: true,
      acceptedTypes: 'PDF,JPG,PNG',
      maxSizeMb: 5
    });
  }

  addSelectedPresetDoc(): void {
    const spec = STANDARD_DOCUMENT_CHECKLIST.find((d) => d.code === this.selectedPresetDocCode);
    if (!spec) return;
    if (this.formCfg.requiredDocuments.some((d) => d.code.trim().toUpperCase() === spec.code)) {
      this.notifications.info('Already in Checklist', `${spec.code} (${spec.name}) is already included.`);
      return;
    }
    this.formCfg.requiredDocuments.push({ ...spec });
  }

  loadStandardChecklist(): void {
    const existingCodes = new Set(
      this.formCfg.requiredDocuments.map((d) => d.code.trim().toUpperCase()).filter(Boolean)
    );
    let added = 0;
    for (const spec of STANDARD_DOCUMENT_CHECKLIST) {
      if (!existingCodes.has(spec.code)) {
        this.formCfg.requiredDocuments.push({ ...spec });
        existingCodes.add(spec.code);
        added++;
      }
    }
    if (added > 0) {
      this.notifications.success('Standard Checklist Loaded', `Added ${added} standard document requirement(s).`);
    } else {
      this.notifications.info('Checklist Up to Date', 'All 14 standard documents (DOC_001–DOC_014) are already present.');
    }
  }

  async saveFormConfig(): Promise<void> {
    if (!this.formCycleId) return;
    this.saving.set(true);
    try {
      const normalizedFields = this.formCfg.fields.map((f) => ({
        ...f,
        options:
          f.fieldType === 'select'
            ? (f.options ?? []).map((o) => o.trim()).filter(Boolean)
            : null
      }));
      await firstValueFrom(
        this.admissionsApi.upsertFormConfig({
          collegeId: this.context.selectedCollegeId(),
          admissionCycleId: this.formCycleId,
          ...this.formCfg,
          fields: normalizedFields
        })
      );
      this.notifications.success('Form configuration saved');
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  openCycleDrawer(item?: AdmissionCycle): void {
    this.editingCycleId.set(item?.id ?? null);
    const defaultStages: AdmissionWorkflowStageConfig[] = [
      { order: 1, stage: 'Submitted' as AdmissionStage, label: 'Application Submitted', isRequired: true, responsibleRole: 'Applicant' },
      { order: 2, stage: 'Verification' as AdmissionStage, label: 'Document Verification', isRequired: true, responsibleRole: 'CollegeAdmin' },
      { order: 3, stage: 'EligibilityReview' as AdmissionStage, label: 'Eligibility Review', isRequired: true, responsibleRole: 'Principal' },
      { order: 4, stage: 'MeritSelection' as AdmissionStage, label: 'Merit & Selection', isRequired: true, responsibleRole: 'HOD' },
      { order: 5, stage: 'CounselingScheduled' as AdmissionStage, label: 'Counseling Session', isRequired: false, responsibleRole: 'HOD' },
      { order: 6, stage: 'SeatAllocated' as AdmissionStage, label: 'Seat Allocation', isRequired: true, responsibleRole: 'CollegeAdmin' },
      { order: 7, stage: 'Approved' as AdmissionStage, label: 'Admission Approval', isRequired: true, responsibleRole: 'Principal' },
      { order: 8, stage: 'OfferIssued' as AdmissionStage, label: 'Offer Letter Issued', isRequired: true, responsibleRole: 'CollegeAdmin' },
      { order: 9, stage: 'FeePaid' as AdmissionStage, label: 'Admission Fee Payment', isRequired: true, responsibleRole: 'Accountant' },
      { order: 10, stage: 'Enrolled' as AdmissionStage, label: 'Enrollment Confirmed', isRequired: true, responsibleRole: 'CollegeAdmin' }
    ];

    this.cycleForm = {
      academicYearId: item?.academicYearId ?? this.academicYears()[0]?.id ?? '',
      code: item?.code ?? '',
      title: item?.title ?? '',
      announcementSummary: item?.announcementSummary ?? '',
      startDate: item?.startDate ?? '2026-04-01',
      endDate: item?.endDate ?? '2026-08-31',
      applicationFeeAmount: item?.applicationFeeAmount ?? 500,
      admissionFeeAmount: item?.admissionFeeAmount ?? 5000,
      currencyCode: item?.currencyCode ?? 'INR',
      defaultMinimumPercentage: item?.defaultMinimumPercentage ?? 60,
      requiresEntranceExam: item?.requiresEntranceExam ?? true,
      requiresCounseling: item?.requiresCounseling ?? true,
      workflowStages: item?.workflowStages.map((s) => ({ ...s })) ?? defaultStages,
      studentIdPrefix: item?.studentIdPrefix ?? 'STU',
      isPublished: item?.isPublished ?? true,
      isActive: item?.isActive ?? true
    };
    this.cycleDrawerOpen.set(true);
  }

  async saveCycle(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.cycleForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingCycleId();
      if (id) {
        await firstValueFrom(this.admissionsApi.updateCycle(id, payload));
        this.notifications.success('Admission cycle updated');
      } else {
        await firstValueFrom(this.admissionsApi.createCycle(payload));
        this.notifications.success('Admission cycle created');
      }
      this.cycleDrawerOpen.set(false);
      await this.onCollegeChanged();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteCycle(item: AdmissionCycle): Promise<void> {
    const ok = await this.confirm.confirm({
      header: 'Delete Admission Cycle',
      message: `Remove "${item.title}"?`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;
    try {
      await firstValueFrom(this.admissionsApi.deleteCycle(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Cycle removed');
      await this.onCollegeChanged();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openQuotaDrawer(): void {
    this.quotaForm = {
      admissionCycleId: this.cycles()[0]?.id ?? '',
      courseId: this.courses()[0]?.id ?? '',
      branchId: null,
      category: 'General',
      totalSeats: 30,
      reservedPercentage: 50,
      minimumQualificationPercentage: 60,
      minimumEntranceScore: 40,
      isActive: true
    };
    this.quotaDrawerOpen.set(true);
  }

  async saveQuota(): Promise<void> {
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.admissionsApi.createQuotaRule({ ...this.quotaForm, collegeId: this.context.selectedCollegeId() })
      );
      this.notifications.success('Quota rule added');
      this.quotaDrawerOpen.set(false);
      await this.onCollegeChanged();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteQuota(item: AdmissionQuotaRule): Promise<void> {
    const ok = await this.confirm.confirm({
      header: 'Delete Quota Rule',
      message: `Remove ${item.category} quota for ${item.courseName}?`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;
    try {
      await firstValueFrom(this.admissionsApi.deleteQuotaRule(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Quota rule removed');
      await this.onCollegeChanged();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }
}
