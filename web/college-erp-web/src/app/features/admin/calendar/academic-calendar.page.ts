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
  AcademicCalendarEvent,
  AcademicPeriodStatus,
  AcademicYear,
  BulkImportResult,
  CalendarEventType,
  Holiday,
  HolidayType,
  Semester,
  WorkingDay,
  WorkingDayItemPayload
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

type CalendarTab = 'years' | 'semesters' | 'working-days' | 'holidays' | 'events';

@Component({
  selector: 'app-academic-calendar-page',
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
        title="Academic Calendar & Schedules"
        subtitle="Define academic years, semesters, weekly working-day schedules, holidays, and institutional events."
      />

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
          <p-tab value="years">Academic Years</p-tab>
          <p-tab value="semesters">Semesters</p-tab>
          <p-tab value="working-days">Working Days</p-tab>
          <p-tab value="holidays">Holiday Calendar</p-tab>
          <p-tab value="events">Academic Calendar Events</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- Academic Years -->
          <p-tabpanel value="years">
            <div class="pt-4">
              <app-data-table
                title="Academic Years"
                subtitle="Institutional year boundaries and current-year flag"
                [columns]="yearColumns"
                [rows]="asRecordRows(years())"
                [totalRecords]="yearTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="yearLoading()"
                [error]="yearError()"
                searchPlaceholder="Search academic years..."
                (queryChange)="loadYears($event)"
                (retry)="loadYears()"
              >
                <div table-actions class="flex items-center gap-2">
                  <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportYears()" />
                  @if (canManage()) {
                    <p-button label="New Academic Year" icon="pi pi-plus" size="small" (onClick)="openYearDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.startDate }} to {{ row.endDate }}</td>
                  <td>
                    <app-status-badge [label]="row.status" [tone]="row.status === 'Active' ? 'success' : 'neutral'" />
                  </td>
                  <td>
                    <app-status-badge [label]="row.isCurrent ? 'Current Year' : 'Non-Current'" [tone]="row.isCurrent ? 'info' : 'neutral'" />
                  </td>
                  <td class="text-right">
                    @if (canManage()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.name" (onClick)="openYearDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.name" (onClick)="deleteYear(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Semesters -->
          <p-tabpanel value="semesters">
            <div class="pt-4">
              <app-data-table
                title="Semesters & Terms"
                subtitle="Academic semesters with registration and exam milestones"
                [columns]="semesterColumns"
                [rows]="asRecordRows(semesters())"
                [totalRecords]="semTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="semLoading()"
                [error]="semError()"
                searchPlaceholder="Search semesters..."
                (queryChange)="loadSemesters($event)"
                (retry)="loadSemesters()"
              >
                <div table-actions class="flex items-center gap-2">
                  <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportSemesters()" />
                  @if (canManage()) {
                    <p-button label="New Semester" icon="pi pi-plus" size="small" (onClick)="openSemesterDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.academicYearName }}</td>
                  <td>Sem #{{ row.sequenceNumber }}</td>
                  <td>{{ row.startDate }} to {{ row.endDate }}</td>
                  <td>
                    <app-status-badge [label]="row.isCurrent ? 'Current' : row.status" [tone]="row.isCurrent ? 'success' : 'neutral'" />
                  </td>
                  <td class="text-right">
                    @if (canManage()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.name" (onClick)="openSemesterDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.name" (onClick)="deleteSemester(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Working Days -->
          <p-tabpanel value="working-days">
            <div class="pt-4 space-y-4">
              <section class="surface-card p-5 space-y-4">
                <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
                  <div>
                    <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">Weekly Working Days & Shift Hours</h2>
                    <p class="text-xs text-[var(--text-secondary)] m-0">Configure default institutional schedule or campus override.</p>
                  </div>
                  <div class="flex items-center gap-2">
                    <label for="wd-campus-scope" class="text-xs font-medium text-[var(--text-secondary)]">Scope:</label>
                    <p-select
                      inputId="wd-campus-scope"
                      [options]="campuses()"
                      optionLabel="name"
                      optionValue="id"
                      [ngModel]="workingCampusId()"
                      (ngModelChange)="workingCampusId.set($event); loadWorkingDays()"
                      [showClear]="true"
                      placeholder="College Default"
                      styleClass="w-52 text-xs"
                    />
                    @if (canManage()) {
                      <p-button
                        label="Save Schedule"
                        icon="pi pi-save"
                        size="small"
                        [loading]="saving()"
                        (onClick)="saveWorkingDays()"
                       />
                    }
                  </div>
                </div>

                <div class="overflow-x-auto">
                  <table class="w-full text-sm border-collapse">
                    <thead>
                      <tr class="border-b border-[var(--border-subtle)] text-left text-xs uppercase text-[var(--text-muted)]">
                        <th class="py-2.5 pr-4">Day</th>
                        <th class="py-2.5 px-3">Working</th>
                        <th class="py-2.5 px-3">Half Day</th>
                        <th class="py-2.5 px-3">Start</th>
                        <th class="py-2.5 px-3">End</th>
                        <th class="py-2.5 pl-3">Notes</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (day of workingDaysDraft(); track day.dayOfWeek) {
                        <tr class="border-b border-[var(--border-subtle)]">
                          <td class="py-2.5 pr-4 font-medium">{{ day.dayName }}</td>
                          <td class="py-2.5 px-3">
                            <p-checkbox
                              [inputId]="'wd-work-' + day.dayOfWeek"
                              [(ngModel)]="day.isWorkingDay"
                              [binary]="true"
                              [disabled]="!canManage()"
                            />
                            <label [for]="'wd-work-' + day.dayOfWeek" class="sr-only">Working day for {{ day.dayName }}</label>
                          </td>
                          <td class="py-2.5 px-3">
                            <p-checkbox
                              [inputId]="'wd-half-' + day.dayOfWeek"
                              [(ngModel)]="day.isHalfDay"
                              [binary]="true"
                              [disabled]="!day.isWorkingDay || !canManage()"
                            />
                            <label [for]="'wd-half-' + day.dayOfWeek" class="sr-only">Half day for {{ day.dayName }}</label>
                          </td>
                          <td class="py-2.5 px-3">
                            <label [for]="'wd-start-' + day.dayOfWeek" class="sr-only">Start time</label>
                            <input
                              [id]="'wd-start-' + day.dayOfWeek"
                              type="time"
                              pInputText
                              [(ngModel)]="day.startTime"
                              [disabled]="!day.isWorkingDay || !canManage()"
                              class="text-xs w-28"
                            />
                          </td>
                          <td class="py-2.5 px-3">
                            <label [for]="'wd-end-' + day.dayOfWeek" class="sr-only">End time</label>
                            <input
                              [id]="'wd-end-' + day.dayOfWeek"
                              type="time"
                              pInputText
                              [(ngModel)]="day.endTime"
                              [disabled]="!day.isWorkingDay || !canManage()"
                              class="text-xs w-28"
                            />
                          </td>
                          <td class="py-2.5 pl-3">
                            <label [for]="'wd-notes-' + day.dayOfWeek" class="sr-only">Notes</label>
                            <input
                              [id]="'wd-notes-' + day.dayOfWeek"
                              type="text"
                              pInputText
                              [(ngModel)]="day.notes"
                              [disabled]="!canManage()"
                              placeholder="Optional notes"
                              class="text-xs w-full min-w-36"
                            />
                          </td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              </section>
            </div>
          </p-tabpanel>

          <!-- Holidays -->
          <p-tabpanel value="holidays">
            <div class="pt-4">
              <app-data-table
                title="Holiday Calendar"
                subtitle="National, regional, institutional, and examination breaks"
                [columns]="holidayColumns"
                [rows]="asRecordRows(holidays())"
                [totalRecords]="holidayTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="holidayLoading()"
                [error]="holidayError()"
                searchPlaceholder="Search holidays..."
                (queryChange)="loadHolidays($event)"
                (retry)="loadHolidays()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportHolidays()" />
                  @if (canManage()) {
                    <p-button label="Import CSV" icon="pi pi-upload" severity="secondary" [outlined]="true" size="small" (onClick)="openImport('holidays')" />
                    <p-button label="New Holiday" icon="pi pi-plus" size="small" (onClick)="openHolidayDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.date }}{{ row.endDate ? ' to ' + row.endDate : '' }}</td>
                  <td><app-status-badge [label]="row.holidayType" tone="info" /></td>
                  <td>{{ row.campusName || 'All Campuses' }}</td>
                  <td>{{ row.isRecurring ? 'Annual' : 'One-time' }}</td>
                  <td class="text-right">
                    @if (canManage()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.name" (onClick)="openHolidayDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.name" (onClick)="deleteHoliday(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Academic Calendar Events -->
          <p-tabpanel value="events">
            <div class="pt-4">
              <app-data-table
                title="Academic Calendar Events"
                subtitle="Orientation, registration, midterm, final exam, and convocation schedules"
                [columns]="eventColumns"
                [rows]="asRecordRows(events())"
                [totalRecords]="eventTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="eventLoading()"
                [error]="eventError()"
                searchPlaceholder="Search events..."
                (queryChange)="loadEvents($event)"
                (retry)="loadEvents()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportEvents()" />
                  @if (canManage()) {
                    <p-button label="Import CSV" icon="pi pi-upload" severity="secondary" [outlined]="true" size="small" (onClick)="openImport('events')" />
                    <p-button label="New Event" icon="pi pi-plus" size="small" (onClick)="openEventDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-medium">{{ row.title }}</td>
                  <td><app-status-badge [label]="row.eventType" tone="info" /></td>
                  <td>{{ row.academicYearName }}{{ row.semesterName ? ' · ' + row.semesterName : '' }}</td>
                  <td>{{ row.startDate }}{{ row.endDate ? ' to ' + row.endDate : '' }}</td>
                  <td>
                    <app-status-badge [label]="row.isPublished ? 'Published' : 'Draft'" [tone]="row.isPublished ? 'success' : 'neutral'" />
                  </td>
                  <td class="text-right">
                    @if (canManage()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.title" (onClick)="openEventDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.title" (onClick)="deleteEvent(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>

      <!-- Academic Year Drawer -->
      <p-drawer appendTo="body" [visible]="yearDrawerOpen()" (visibleChange)="yearDrawerOpen.set($event)" position="right" [header]="editingYearId() ? 'Edit Academic Year' : 'Create Academic Year'" styleClass="w-full sm:w-[28rem]">
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="ay-code" class="block text-sm font-medium">Code</label>
            <input id="ay-code" type="text" pInputText [(ngModel)]="yearForm.code" [disabled]="!!editingYearId()" placeholder="2026-27" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="ay-name" class="block text-sm font-medium">Name</label>
            <input id="ay-name" type="text" pInputText [(ngModel)]="yearForm.name" placeholder="Academic Year 2026-2027" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="ay-start" class="block text-sm font-medium">Start Date</label>
              <input id="ay-start" type="date" pInputText [(ngModel)]="yearForm.startDate" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="ay-end" class="block text-sm font-medium">End Date</label>
              <input id="ay-end" type="date" pInputText [(ngModel)]="yearForm.endDate" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="ay-status" class="block text-sm font-medium">Status</label>
            <p-select inputId="ay-status" [options]="periodStatuses" [(ngModel)]="yearForm.status" styleClass="w-full" />
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="ay-current" [(ngModel)]="yearForm.isCurrent" [binary]="true" />
            <label for="ay-current" class="text-sm font-medium">Set as current academic year</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="yearDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveYear()" />
          </div>
        </div>
      </p-drawer>

      <!-- Semester Drawer -->
      <p-drawer appendTo="body" [visible]="semDrawerOpen()" (visibleChange)="semDrawerOpen.set($event)" position="right" [header]="editingSemId() ? 'Edit Semester' : 'Create Semester'" styleClass="w-full sm:w-[30rem]">
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="sem-ay" class="block text-sm font-medium">Academic Year</label>
            <p-select inputId="sem-ay" [options]="allYears()" optionLabel="name" optionValue="id" [(ngModel)]="semForm.academicYearId" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="sem-code" class="block text-sm font-medium">Code</label>
              <input id="sem-code" type="text" pInputText [(ngModel)]="semForm.code" [disabled]="!!editingSemId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="sem-seq" class="block text-sm font-medium">Sequence #</label>
              <p-inputNumber inputId="sem-seq" [(ngModel)]="semForm.sequenceNumber" [min]="1" [max]="16" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="sem-name" class="block text-sm font-medium">Semester Name</label>
            <input id="sem-name" type="text" pInputText [(ngModel)]="semForm.name" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="sem-start" class="block text-sm font-medium">Start Date</label>
              <input id="sem-start" type="date" pInputText [(ngModel)]="semForm.startDate" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="sem-end" class="block text-sm font-medium">End Date</label>
              <input id="sem-end" type="date" pInputText [(ngModel)]="semForm.endDate" class="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="sem-reg" class="block text-sm font-medium">Registration Deadline</label>
              <input id="sem-reg" type="date" pInputText [(ngModel)]="semForm.registrationDeadline" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="sem-exam" class="block text-sm font-medium">Exam Start</label>
              <input id="sem-exam" type="date" pInputText [(ngModel)]="semForm.examStartDate" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="sem-status" class="block text-sm font-medium">Status</label>
            <p-select inputId="sem-status" [options]="periodStatuses" [(ngModel)]="semForm.status" styleClass="w-full" />
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="sem-current" [(ngModel)]="semForm.isCurrent" [binary]="true" />
            <label for="sem-current" class="text-sm font-medium">Set as current semester</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="semDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveSemester()" />
          </div>
        </div>
      </p-drawer>

      <!-- Holiday Drawer -->
      <p-drawer appendTo="body" [visible]="holidayDrawerOpen()" (visibleChange)="holidayDrawerOpen.set($event)" position="right" [header]="editingHolidayId() ? 'Edit Holiday' : 'Create Holiday'" styleClass="w-full sm:w-[28rem]">
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="hol-name" class="block text-sm font-medium">Holiday Name</label>
            <input id="hol-name" type="text" pInputText [(ngModel)]="holidayForm.name" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="hol-date" class="block text-sm font-medium">Date</label>
              <input id="hol-date" type="date" pInputText [(ngModel)]="holidayForm.date" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="hol-end" class="block text-sm font-medium">End Date (optional)</label>
              <input id="hol-end" type="date" pInputText [(ngModel)]="holidayForm.endDate" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="hol-type" class="block text-sm font-medium">Type</label>
            <p-select inputId="hol-type" [options]="holidayTypes" [(ngModel)]="holidayForm.holidayType" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="hol-ay" class="block text-sm font-medium">Academic Year</label>
              <p-select inputId="hol-ay" [options]="allYears()" optionLabel="name" optionValue="id" [(ngModel)]="holidayForm.academicYearId" [showClear]="true" placeholder="Any" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="hol-campus" class="block text-sm font-medium">Campus</label>
              <p-select inputId="hol-campus" [options]="campuses()" optionLabel="name" optionValue="id" [(ngModel)]="holidayForm.campusId" [showClear]="true" placeholder="All Campuses" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="hol-desc" class="block text-sm font-medium">Description</label>
            <textarea id="hol-desc" pTextarea rows="2" [(ngModel)]="holidayForm.description" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="hol-rec" [(ngModel)]="holidayForm.isRecurring" [binary]="true" />
            <label for="hol-rec" class="text-sm font-medium">Recurring annual holiday</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="holidayDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveHoliday()" />
          </div>
        </div>
      </p-drawer>

      <!-- Calendar Event Drawer -->
      <p-drawer appendTo="body" [visible]="eventDrawerOpen()" (visibleChange)="eventDrawerOpen.set($event)" position="right" [header]="editingEventId() ? 'Edit Calendar Event' : 'Create Calendar Event'" styleClass="w-full sm:w-[28rem]">
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="evt-ay" class="block text-sm font-medium">Academic Year</label>
            <p-select inputId="evt-ay" [options]="allYears()" optionLabel="name" optionValue="id" [(ngModel)]="eventForm.academicYearId" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="evt-sem" class="block text-sm font-medium">Semester (optional)</label>
              <p-select inputId="evt-sem" [options]="allSemesters()" optionLabel="name" optionValue="id" [(ngModel)]="eventForm.semesterId" [showClear]="true" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="evt-type" class="block text-sm font-medium">Event Type</label>
              <p-select inputId="evt-type" [options]="eventTypes" [(ngModel)]="eventForm.eventType" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="evt-title" class="block text-sm font-medium">Title</label>
            <input id="evt-title" type="text" pInputText [(ngModel)]="eventForm.title" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="evt-start" class="block text-sm font-medium">Start Date</label>
              <input id="evt-start" type="date" pInputText [(ngModel)]="eventForm.startDate" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="evt-end" class="block text-sm font-medium">End Date (optional)</label>
              <input id="evt-end" type="date" pInputText [(ngModel)]="eventForm.endDate" class="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="evt-desc" class="block text-sm font-medium">Description</label>
            <textarea id="evt-desc" pTextarea rows="2" [(ngModel)]="eventForm.description" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="evt-pub" [(ngModel)]="eventForm.isPublished" [binary]="true" />
            <label for="evt-pub" class="text-sm font-medium">Publish to academic calendar</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="eventDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveEvent()" />
          </div>
        </div>
      </p-drawer>

      <app-bulk-import-dialog
        [visible]="importDialogOpen()"
        (visibleChange)="importDialogOpen.set($event)"
        [title]="importTitle()"
        [columns]="importColumns()"
        [sampleFileName]="importSampleFile()"
        [sampleCsvContent]="importSampleCsv()"
        [importHandler]="importHandler()"
        (completed)="onCollegeChanged()"
      />
    </div>
  `
})
export class AcademicCalendarPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly confirm = inject(ConfirmDialogService);

  protected readonly activeTab = signal<CalendarTab>('years');
  protected readonly saving = signal(false);

  protected readonly campuses = signal<Campus[]>([]);
  protected readonly allYears = signal<AcademicYear[]>([]);
  protected readonly allSemesters = signal<Semester[]>([]);

  protected readonly years = signal<AcademicYear[]>([]);
  protected readonly yearTotal = signal(0);
  protected readonly yearLoading = signal(false);
  protected readonly yearError = signal<ApiError | null>(null);
  private yearQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'desc' };

  protected readonly semesters = signal<Semester[]>([]);
  protected readonly semTotal = signal(0);
  protected readonly semLoading = signal(false);
  protected readonly semError = signal<ApiError | null>(null);
  private semQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly holidays = signal<Holiday[]>([]);
  protected readonly holidayTotal = signal(0);
  protected readonly holidayLoading = signal(false);
  protected readonly holidayError = signal<ApiError | null>(null);
  private holidayQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly events = signal<AcademicCalendarEvent[]>([]);
  protected readonly eventTotal = signal(0);
  protected readonly eventLoading = signal(false);
  protected readonly eventError = signal<ApiError | null>(null);
  private eventQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly workingCampusId = signal<string | null>(null);
  protected readonly workingDaysDraft = signal<(WorkingDayItemPayload & { dayName: string })[]>([]);

  protected readonly yearDrawerOpen = signal(false);
  protected readonly editingYearId = signal<string | null>(null);
  protected yearForm = {
    code: '',
    name: '',
    startDate: '2026-08-01',
    endDate: '2027-06-30',
    isCurrent: true,
    status: 'Active' as AcademicPeriodStatus
  };

  protected readonly semDrawerOpen = signal(false);
  protected readonly editingSemId = signal<string | null>(null);
  protected semForm = {
    academicYearId: '',
    code: '',
    name: '',
    sequenceNumber: 1,
    startDate: '2026-08-01',
    endDate: '2026-12-20',
    registrationDeadline: null as string | null,
    examStartDate: null as string | null,
    isCurrent: true,
    status: 'Active' as AcademicPeriodStatus
  };

  protected readonly holidayDrawerOpen = signal(false);
  protected readonly editingHolidayId = signal<string | null>(null);
  protected holidayForm = {
    academicYearId: null as string | null,
    campusId: null as string | null,
    name: '',
    date: '2026-10-02',
    endDate: null as string | null,
    holidayType: 'National' as HolidayType,
    isRecurring: true,
    description: ''
  };

  protected readonly eventDrawerOpen = signal(false);
  protected readonly editingEventId = signal<string | null>(null);
  protected eventForm = {
    academicYearId: '',
    semesterId: null as string | null,
    title: '',
    eventType: 'Orientation' as CalendarEventType,
    startDate: '2026-08-10',
    endDate: null as string | null,
    description: '',
    isPublished: true
  };

  protected readonly importDialogOpen = signal(false);
  protected readonly importTitle = signal('Bulk Import');
  protected readonly importColumns = signal<string[]>([]);
  protected readonly importSampleFile = signal('holidays.csv');
  protected readonly importSampleCsv = signal('');
  protected readonly importHandler = signal<(file: File) => Observable<BulkImportResult>>((f) =>
    this.adminApi.importHolidays(f)
  );

  protected readonly periodStatuses: AcademicPeriodStatus[] = ['Planned', 'Active', 'Completed', 'Archived'];
  protected readonly holidayTypes: HolidayType[] = [
    'National',
    'Regional',
    'Institutional',
    'AcademicBreak',
    'ExamBreak'
  ];
  protected readonly eventTypes: CalendarEventType[] = [
    'Orientation',
    'ClassesStart',
    'ClassesEnd',
    'MidtermExam',
    'FinalExam',
    'Registration',
    'Convocation',
    'Workshop',
    'Deadline',
    'Other'
  ];

  protected readonly yearColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Academic Year', sortable: true },
    { field: 'startDate', header: 'Duration', sortable: true },
    { field: 'status', header: 'Status' },
    { field: 'isCurrent', header: 'Current' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly semesterColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Semester', sortable: true },
    { field: 'academicYearName', header: 'Academic Year' },
    { field: 'sequenceNumber', header: 'Seq', sortable: true },
    { field: 'startDate', header: 'Duration' },
    { field: 'isCurrent', header: 'State' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly holidayColumns: DataTableColumn[] = [
    { field: 'name', header: 'Holiday', sortable: true },
    { field: 'date', header: 'Date(s)', sortable: true },
    { field: 'holidayType', header: 'Category' },
    { field: 'campusName', header: 'Campus' },
    { field: 'isRecurring', header: 'Recurrence' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly eventColumns: DataTableColumn[] = [
    { field: 'title', header: 'Event', sortable: true },
    { field: 'eventType', header: 'Type' },
    { field: 'academicYearName', header: 'Term' },
    { field: 'startDate', header: 'Schedule', sortable: true },
    { field: 'isPublished', header: 'Visibility' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  protected canManage(): boolean {
    return this.auth.hasPermission('admin.calendar.manage');
  }

  protected asRecordRows<T>(items: T[]): Record<string, unknown>[] {
    return items as unknown as Record<string, unknown>[];
  }

  protected onTabChange(val: string | number | undefined): void {
    if (val) this.activeTab.set(String(val) as CalendarTab);
  }

  onCollegeChanged(): void {
    void Promise.all([
      this.loadLookups(),
      this.loadYears(),
      this.loadSemesters(),
      this.loadWorkingDays(),
      this.loadHolidays(),
      this.loadEvents()
    ]);
  }

  private async loadLookups(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    try {
      const [campusList, yearsRes, semRes] = await Promise.all([
        firstValueFrom(this.adminApi.getCampuses(collegeId)),
        firstValueFrom(this.adminApi.getAcademicYears({ pageNumber: 1, pageSize: 50, collegeId })),
        firstValueFrom(this.adminApi.getSemesters({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.campuses.set(campusList);
      this.allYears.set(yearsRes.items);
      this.allSemesters.set(semRes.items);
    } catch {
      // Handled per grid
    }
  }

  async loadYears(change?: DataTableQueryChange): Promise<void> {
    if (change) this.yearQuery = change;
    this.yearLoading.set(true);
    this.yearError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getAcademicYears({ ...this.yearQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.years.set(res.items);
      this.yearTotal.set(res.totalCount);
    } catch (err) {
      this.yearError.set(parseApiError(err));
    } finally {
      this.yearLoading.set(false);
    }
  }

  async loadSemesters(change?: DataTableQueryChange): Promise<void> {
    if (change) this.semQuery = change;
    this.semLoading.set(true);
    this.semError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getSemesters({ ...this.semQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.semesters.set(res.items);
      this.semTotal.set(res.totalCount);
    } catch (err) {
      this.semError.set(parseApiError(err));
    } finally {
      this.semLoading.set(false);
    }
  }

  async loadWorkingDays(): Promise<void> {
    try {
      const items: WorkingDay[] = await firstValueFrom(
        this.adminApi.getWorkingDays(this.context.selectedCollegeId(), this.workingCampusId())
      );
      this.workingDaysDraft.set(
        items.map((d) => ({
          dayOfWeek: d.dayOfWeek,
          dayName: d.dayName,
          isWorkingDay: d.isWorkingDay,
          isHalfDay: d.isHalfDay,
          startTime: d.startTime,
          endTime: d.endTime,
          notes: d.notes ?? ''
        }))
      );
    } catch (err) {
      this.notifications.error('Working days load failed', parseApiError(err).detail);
    }
  }

  async saveWorkingDays(): Promise<void> {
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.adminApi.upsertWorkingDays({
          collegeId: this.context.selectedCollegeId(),
          campusId: this.workingCampusId(),
          days: this.workingDaysDraft().map((d) => ({
            dayOfWeek: d.dayOfWeek,
            isWorkingDay: d.isWorkingDay,
            isHalfDay: d.isWorkingDay && d.isHalfDay,
            startTime: d.startTime,
            endTime: d.endTime,
            notes: d.notes || null
          }))
        })
      );
      this.notifications.success('Working day schedule saved');
      await this.loadWorkingDays();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async loadHolidays(change?: DataTableQueryChange): Promise<void> {
    if (change) this.holidayQuery = change;
    this.holidayLoading.set(true);
    this.holidayError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getHolidays({ ...this.holidayQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.holidays.set(res.items);
      this.holidayTotal.set(res.totalCount);
    } catch (err) {
      this.holidayError.set(parseApiError(err));
    } finally {
      this.holidayLoading.set(false);
    }
  }

  async loadEvents(change?: DataTableQueryChange): Promise<void> {
    if (change) this.eventQuery = change;
    this.eventLoading.set(true);
    this.eventError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getCalendarEvents({ ...this.eventQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.events.set(res.items);
      this.eventTotal.set(res.totalCount);
    } catch (err) {
      this.eventError.set(parseApiError(err));
    } finally {
      this.eventLoading.set(false);
    }
  }

  openYearDrawer(item?: AcademicYear): void {
    this.editingYearId.set(item?.id ?? null);
    this.yearForm = {
      code: item?.code ?? '',
      name: item?.name ?? '',
      startDate: item?.startDate ?? '2026-08-01',
      endDate: item?.endDate ?? '2027-06-30',
      isCurrent: item?.isCurrent ?? false,
      status: item?.status ?? 'Planned'
    };
    this.yearDrawerOpen.set(true);
  }

  async saveYear(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.yearForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingYearId();
      if (id) {
        await firstValueFrom(this.adminApi.updateAcademicYear(id, payload));
        this.notifications.success('Academic year updated');
      } else {
        await firstValueFrom(this.adminApi.createAcademicYear(payload));
        this.notifications.success('Academic year created');
      }
      this.yearDrawerOpen.set(false);
      await Promise.all([this.loadLookups(), this.loadYears()]);
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteYear(item: AcademicYear): Promise<void> {
    const ok = await this.confirm.confirm({ header: 'Delete Academic Year', message: `Remove "${item.name}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteAcademicYear(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Academic year removed');
      await Promise.all([this.loadLookups(), this.loadYears()]);
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openSemesterDrawer(item?: Semester): void {
    this.editingSemId.set(item?.id ?? null);
    this.semForm = {
      academicYearId: item?.academicYearId ?? this.allYears()[0]?.id ?? '',
      code: item?.code ?? '',
      name: item?.name ?? '',
      sequenceNumber: item?.sequenceNumber ?? 1,
      startDate: item?.startDate ?? '2026-08-01',
      endDate: item?.endDate ?? '2026-12-20',
      registrationDeadline: item?.registrationDeadline ?? null,
      examStartDate: item?.examStartDate ?? null,
      isCurrent: item?.isCurrent ?? false,
      status: item?.status ?? 'Planned'
    };
    this.semDrawerOpen.set(true);
  }

  async saveSemester(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.semForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingSemId();
      if (id) {
        await firstValueFrom(this.adminApi.updateSemester(id, payload));
        this.notifications.success('Semester updated');
      } else {
        await firstValueFrom(this.adminApi.createSemester(payload));
        this.notifications.success('Semester created');
      }
      this.semDrawerOpen.set(false);
      await Promise.all([this.loadLookups(), this.loadSemesters()]);
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteSemester(item: Semester): Promise<void> {
    const ok = await this.confirm.confirm({ header: 'Delete Semester', message: `Remove "${item.name}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteSemester(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Semester removed');
      await Promise.all([this.loadLookups(), this.loadSemesters()]);
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openHolidayDrawer(item?: Holiday): void {
    this.editingHolidayId.set(item?.id ?? null);
    this.holidayForm = {
      academicYearId: item?.academicYearId ?? null,
      campusId: item?.campusId ?? null,
      name: item?.name ?? '',
      date: item?.date ?? '2026-10-02',
      endDate: item?.endDate ?? null,
      holidayType: item?.holidayType ?? 'National',
      isRecurring: item?.isRecurring ?? false,
      description: item?.description ?? ''
    };
    this.holidayDrawerOpen.set(true);
  }

  async saveHoliday(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.holidayForm, endDate: this.holidayForm.endDate || null, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingHolidayId();
      if (id) {
        await firstValueFrom(this.adminApi.updateHoliday(id, payload));
        this.notifications.success('Holiday updated');
      } else {
        await firstValueFrom(this.adminApi.createHoliday(payload));
        this.notifications.success('Holiday created');
      }
      this.holidayDrawerOpen.set(false);
      await this.loadHolidays();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteHoliday(item: Holiday): Promise<void> {
    const ok = await this.confirm.confirm({ header: 'Delete Holiday', message: `Remove "${item.name}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteHoliday(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Holiday removed');
      await this.loadHolidays();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openEventDrawer(item?: AcademicCalendarEvent): void {
    this.editingEventId.set(item?.id ?? null);
    this.eventForm = {
      academicYearId: item?.academicYearId ?? this.allYears()[0]?.id ?? '',
      semesterId: item?.semesterId ?? null,
      title: item?.title ?? '',
      eventType: item?.eventType ?? 'Orientation',
      startDate: item?.startDate ?? '2026-08-10',
      endDate: item?.endDate ?? null,
      description: item?.description ?? '',
      isPublished: item?.isPublished ?? true
    };
    this.eventDrawerOpen.set(true);
  }

  async saveEvent(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.eventForm, endDate: this.eventForm.endDate || null, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingEventId();
      if (id) {
        await firstValueFrom(this.adminApi.updateCalendarEvent(id, payload));
        this.notifications.success('Calendar event updated');
      } else {
        await firstValueFrom(this.adminApi.createCalendarEvent(payload));
        this.notifications.success('Calendar event created');
      }
      this.eventDrawerOpen.set(false);
      await this.loadEvents();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteEvent(item: AcademicCalendarEvent): Promise<void> {
    const ok = await this.confirm.confirm({ header: 'Delete Calendar Event', message: `Remove "${item.title}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteCalendarEvent(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Calendar event removed');
      await this.loadEvents();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openImport(target: 'holidays' | 'events'): void {
    const collegeId = this.context.selectedCollegeId();
    if (target === 'holidays') {
      this.importTitle.set('Bulk Import Holidays');
      this.importColumns.set(['Name', 'Date', 'EndDate', 'HolidayType', 'IsRecurring', 'Description', 'CampusCode', 'AcademicYearCode']);
      this.importSampleFile.set('holidays-sample.csv');
      this.importSampleCsv.set(
        'Name,Date,EndDate,HolidayType,IsRecurring,Description,CampusCode,AcademicYearCode\nFounder Day,2026-09-15,,Institutional,true,Annual celebration,,2026-27\n'
      );
      this.importHandler.set((f) => this.adminApi.importHolidays(f, collegeId));
    } else {
      this.importTitle.set('Bulk Import Academic Calendar Events');
      this.importColumns.set(['AcademicYearCode', 'SemesterCode', 'Title', 'EventType', 'StartDate', 'EndDate', 'Description', 'IsPublished']);
      this.importSampleFile.set('calendar-events-sample.csv');
      this.importSampleCsv.set(
        'AcademicYearCode,SemesterCode,Title,EventType,StartDate,EndDate,Description,IsPublished\n2026-27,,Freshers Orientation,Orientation,2026-08-03,2026-08-05,Main auditorium induction,true\n'
      );
      this.importHandler.set((f) => this.adminApi.importCalendarEvents(f, collegeId));
    }
    this.importDialogOpen.set(true);
  }

  async exportYears(): Promise<void> {
    const blob = await firstValueFrom(this.adminApi.exportAcademicYears({ ...this.yearQuery, collegeId: this.context.selectedCollegeId() }));
    this.adminApi.downloadBlob(blob, 'academic-years.xlsx');
  }

  async exportSemesters(): Promise<void> {
    const blob = await firstValueFrom(this.adminApi.exportSemesters({ ...this.semQuery, collegeId: this.context.selectedCollegeId() }));
    this.adminApi.downloadBlob(blob, 'semesters.xlsx');
  }

  async exportHolidays(): Promise<void> {
    const blob = await firstValueFrom(this.adminApi.exportHolidays({ ...this.holidayQuery, collegeId: this.context.selectedCollegeId() }));
    this.adminApi.downloadBlob(blob, 'holidays.xlsx');
  }

  async exportEvents(): Promise<void> {
    const blob = await firstValueFrom(this.adminApi.exportCalendarEvents({ ...this.eventQuery, collegeId: this.context.selectedCollegeId() }));
    this.adminApi.downloadBlob(blob, 'academic-calendar-events.xlsx');
  }
}
