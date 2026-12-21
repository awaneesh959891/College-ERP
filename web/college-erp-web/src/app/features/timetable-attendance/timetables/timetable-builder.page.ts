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
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AcademicYear, Branch, Classroom, Course, Section, Semester, Subject } from '@core/admin/admin.models';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import { FacultyListItem } from '@core/faculty/faculty.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { TimetableAttendanceApiService } from '@core/timetable-attendance/timetable-attendance-api.service';
import {
  FacultyAvailabilitySlot,
  ResolvedTimetableView,
  RoomAvailability,
  TimetableConflict,
  TimetableEntry,
  TimetableScheduleDetail,
  TimetableScheduleListItem,
  TimetableSlotKind
} from '@core/timetable-attendance/timetable-attendance.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-timetable-builder-page',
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
        eyebrow="Scheduling & Room Allocation"
        title="Master Timetable Studio"
        subtitle="Create versioned timetables, allocate faculty, rooms & labs with live conflict detection, publish schedules, manage substitutions & inspect role views."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Refresh" icon="pi pi-refresh" severity="secondary" [outlined]="true" size="small" (onClick)="loadAll()" />
          <p-button label="New Timetable" icon="pi pi-plus" size="small" (onClick)="createModalOpen = true" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Master Schedules"
            [value]="'' + schedules().length"
            [hint]="publishedCount() + ' published'"
            icon="pi pi-calendar"
            [loading]="loading()"
          />
          <app-metric-card
            label="Active Slots"
            [value]="'' + (selectedDetail()?.entries?.length ?? 0)"
            [hint]="selectedDetail() ? 'v' + selectedDetail()!.currentVersionNumber + ' · ' + selectedDetail()!.status : 'Select a schedule'"
            icon="pi pi-clock"
            [loading]="loading()"
          />
          <app-metric-card
            label="Substitutions"
            [value]="'' + (selectedDetail()?.substitutions?.length ?? 0)"
            hint="Tracked faculty covers"
            icon="pi pi-arrows-h"
            [loading]="loading()"
          />
          <app-metric-card
            label="Availability Rules"
            [value]="'' + availabilitySlots().length"
            hint="Faculty weekly blocks"
            icon="pi pi-sliders-h"
            [loading]="loading()"
          />
        </div>

        <div class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
          <div class="flex flex-wrap items-center gap-3">
            <label for="tt-select" class="text-xs font-semibold uppercase tracking-wide text-[var(--text-muted)]">Schedule</label>
            <p-select
              inputId="tt-select"
              [options]="schedules()"
              optionLabel="title"
              optionValue="id"
              [(ngModel)]="selectedScheduleId"
              (ngModelChange)="loadDetail()"
              placeholder="Choose timetable..."
              styleClass="w-72"
            />
            @if (selectedDetail(); as det) {
              <app-status-badge [label]="det.status" [tone]="statusTone(det.status)" />
              <span class="text-xs font-mono text-[var(--text-muted)]">v{{ det.currentVersionNumber }} · {{ det.courseName }} {{ det.sectionName ?? '' }}</span>
            }
          </div>

          @if (selectedDetail(); as det) {
            <div class="flex flex-wrap items-center gap-2">
              <p-button label="Add Slot / Lab" icon="pi pi-plus-circle" size="small" (onClick)="openAddSlotModal()" />
              <p-button label="Assign Substitute" icon="pi pi-user-edit" severity="secondary" [outlined]="true" size="small" (onClick)="openSubModal()" />
              <p-button label="New Version" icon="pi pi-copy" severity="secondary" [outlined]="true" size="small" (onClick)="createNewVersion()" />
              <p-button label="Publish Timetable" icon="pi pi-send" severity="success" size="small" (onClick)="publishSchedule()" />
            </div>
          }
        </div>

        @if (loading() && !selectedDetail()) {
          <app-skeleton-loader [rows]="5" />
        } @else {
          <p-tabs [(value)]="activeTab">
            <p-tablist>
              <p-tab value="grid">Weekly Timetable Grid</p-tab>
              <p-tab value="rooms">Room & Lab Availability</p-tab>
              <p-tab value="availability">Faculty Availability</p-tab>
              <p-tab value="history">Versions & Change Log</p-tab>
              <p-tab value="views">Student & Faculty Views</p-tab>
            </p-tablist>

            <p-tabpanels>
              <p-tabpanel value="grid">
                @if (!selectedDetail()) {
                  <app-empty-state title="No timetable created yet" description="Create your first weekly schedule above to start allocating subjects, rooms, and labs." icon="pi pi-calendar" />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-6 gap-3 pt-2">
                    @for (day of weekDays; track day) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-3 flex flex-col gap-2.5 min-h-60">
                        <div class="flex items-center justify-between pb-2 border-b border-[var(--border-subtle)]">
                          <span class="text-xs font-bold uppercase tracking-wider text-[var(--text-primary)]">{{ day }}</span>
                          <span class="text-[11px] font-mono text-[var(--text-muted)]">{{ entriesByDay()[day].length }}</span>
                        </div>
                        @if (entriesByDay()[day].length === 0) {
                          <div class="flex-1 flex items-center justify-center text-xs text-[var(--text-muted)] py-6">
                            No classes
                          </div>
                        } @else {
                          @for (slot of entriesByDay()[day]; track slot.id) {
                            <div
                              class="rounded-xl border p-2.5 space-y-1.5 transition-all duration-150 hover:-translate-y-0.5"
                              [ngClass]="slot.isLabSession ? 'border-indigo-500/35 bg-indigo-500/8' : 'border-[var(--border-subtle)] bg-[var(--surface-muted)]/45'"
                            >
                              <div class="flex items-center justify-between gap-1">
                                <span class="text-[11px] font-mono font-semibold text-[var(--text-brand)]">{{ slot.startTime }}–{{ slot.endTime }}</span>
                                <app-status-badge [label]="slot.slotKind" [tone]="slot.isLabSession ? 'info' : 'neutral'" />
                              </div>
                              <div class="text-xs font-semibold text-[var(--text-primary)] leading-snug">{{ slot.subjectName }}</div>
                              @if (slot.facultyName) {
                                <div class="text-[11px] text-[var(--text-secondary)] truncate"><i class="pi pi-user text-[10px] mr-1"></i>{{ slot.facultyName }}</div>
                              }
                              @if (slot.roomLabel || slot.classroomName) {
                                <div class="text-[11px] text-[var(--text-muted)] truncate"><i class="pi pi-map-marker text-[10px] mr-1"></i>{{ slot.roomLabel ?? slot.classroomName }}</div>
                              }
                              @if (slot.labBatchLabel) {
                                <div class="text-[10px] font-medium text-indigo-600 dark:text-indigo-300">Batch: {{ slot.labBatchLabel }}</div>
                              }
                              <div class="flex justify-end pt-1">
                                <button
                                  type="button"
                                  class="text-[11px] text-rose-500 hover:underline bg-transparent border-0 cursor-pointer"
                                  (click)="removeEntry(slot.id)"
                                >
                                  Remove
                                </button>
                              </div>
                            </div>
                          }
                        }
                      </div>
                    }
                  </div>
                }
              </p-tabpanel>

              <p-tabpanel value="rooms">
                <div class="space-y-4 pt-2">
                  <div class="flex flex-wrap items-center gap-3 rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
                    <p-select [options]="weekDays" [(ngModel)]="roomProbe.dayOfWeek" styleClass="w-40" />
                    <input type="time" pInputText [(ngModel)]="roomProbe.startTime" aria-label="Start time" />
                    <input type="time" pInputText [(ngModel)]="roomProbe.endTime" aria-label="End time" />
                    <p-button label="Check Rooms & Labs" icon="pi pi-search" size="small" (onClick)="loadRoomAvailability()" />
                  </div>
                  <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
                    @for (room of roomAvailability(); track room.classroomId) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-col justify-between gap-2">
                        <div class="flex items-start justify-between gap-2">
                          <div>
                            <div class="text-sm font-semibold text-[var(--text-primary)]">{{ room.roomNumber }} · {{ room.roomName }}</div>
                            <div class="text-xs text-[var(--text-muted)]">{{ room.buildingName }} · {{ room.roomType }} · Cap {{ room.seatingCapacity }}</div>
                          </div>
                          <app-status-badge [label]="room.isAvailableForSlot ? 'Available' : 'Occupied'" [tone]="room.isAvailableForSlot ? 'success' : 'danger'" />
                        </div>
                        @if (room.occupiedBySummary) {
                          <div class="text-xs text-rose-600 dark:text-rose-300">{{ room.occupiedBySummary }}</div>
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <p-tabpanel value="availability">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-5 pt-2">
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Set Faculty Availability Window</h3>
                    <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="availForm.facultyMemberId" placeholder="Faculty *" styleClass="w-full" />
                    <p-select [options]="weekDays" [(ngModel)]="availForm.dayOfWeek" styleClass="w-full" />
                    <div class="grid grid-cols-2 gap-2">
                      <input type="time" pInputText [(ngModel)]="availForm.startTime" />
                      <input type="time" pInputText [(ngModel)]="availForm.endTime" />
                    </div>
                    <div class="flex items-center gap-2">
                      <p-checkbox [(ngModel)]="availForm.isAvailable" [binary]="true" inputId="avail-flag" />
                      <label for="avail-flag" class="text-xs text-[var(--text-secondary)]">Available (uncheck to block slot)</label>
                    </div>
                    <input pInputText [(ngModel)]="availForm.preferenceNote" placeholder="Note (e.g. Research Lab block)" class="w-full" />
                    <p-button label="Save Availability" icon="pi pi-save" size="small" (onClick)="saveAvailability()" />
                  </div>

                  <div class="lg:col-span-2 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Configured Faculty Availability & Blocks</h3>
                    @if (availabilitySlots().length === 0) {
                      <app-empty-state title="No availability constraints" description="Faculty are open during all working hours until specific blocks or preferences are saved." icon="pi pi-check-circle" />
                    } @else {
                      <div class="space-y-2">
                        @for (item of availabilitySlots(); track item.id) {
                          <div class="flex items-center justify-between gap-3 p-3 rounded-xl border border-[var(--border-subtle)]">
                            <div>
                              <div class="text-sm font-semibold text-[var(--text-primary)]">{{ item.facultyName }} · {{ item.dayOfWeek }} {{ item.startTime }}–{{ item.endTime }}</div>
                              <div class="text-xs text-[var(--text-muted)]">{{ item.preferenceNote || 'No remarks' }}</div>
                            </div>
                            <div class="flex items-center gap-2">
                              <app-status-badge [label]="item.isAvailable ? 'Preferred' : 'Blocked'" [tone]="item.isAvailable ? 'success' : 'danger'" />
                              <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="deleteAvailability(item.id)" />
                            </div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <p-tabpanel value="history">
                @if (selectedDetail(); as det) {
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-5 pt-2">
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Version Snapshots</h3>
                      @for (ver of det.versions; track ver.id) {
                        <div class="p-3 rounded-xl border border-[var(--border-subtle)] flex items-center justify-between gap-2">
                          <div>
                            <div class="text-sm font-semibold text-[var(--text-primary)]">Version v{{ ver.versionNumber }} · {{ ver.slotCount }} slots</div>
                            <div class="text-xs text-[var(--text-muted)]">{{ ver.summaryNotes }} · by {{ ver.capturedBy }}</div>
                          </div>
                          <app-status-badge [label]="ver.statusAtSnapshot" [tone]="statusTone(ver.statusAtSnapshot)" />
                        </div>
                      }
                    </div>
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Audit Change Log</h3>
                      <div class="space-y-2 max-h-96 overflow-y-auto">
                        @for (log of det.changeLogs; track log.id) {
                          <div class="p-3 rounded-xl border border-[var(--border-subtle)] text-xs space-y-1">
                            <div class="flex items-center justify-between">
                              <span class="font-semibold text-[var(--text-primary)]">{{ log.changeType }} (v{{ log.versionNumber }})</span>
                              <span class="text-[var(--text-muted)]">{{ log.changedAtUtc | date: 'short' }}</span>
                            </div>
                            <div class="text-[var(--text-secondary)]">{{ log.summary }}</div>
                          </div>
                        }
                      </div>
                    </div>
                  </div>
                }
              </p-tabpanel>

              <p-tabpanel value="views">
                <div class="space-y-4 pt-2">
                  <div class="flex flex-wrap items-center gap-3 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
                    <p-select [options]="['Faculty', 'Student']" [(ngModel)]="roleViewMode" styleClass="w-36" />
                    @if (roleViewMode === 'Faculty') {
                      <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="roleViewTargetId" placeholder="Choose faculty..." styleClass="w-64" />
                    }
                    <p-button label="Load Resolved Timetable" icon="pi pi-eye" size="small" (onClick)="loadRoleView()" />
                  </div>
                  @if (resolvedView(); as rv) {
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <div class="text-sm font-semibold text-[var(--text-primary)]">{{ rv.viewType }} Timetable — {{ rv.targetName }} ({{ rv.entries.length }} classes)</div>
                      <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
                        @for (slot of rv.entries; track slot.id) {
                          <div class="p-3 rounded-xl border border-[var(--border-subtle)] space-y-1">
                            <div class="flex justify-between text-xs">
                              <span class="font-semibold text-[var(--text-brand)]">{{ slot.dayOfWeek }} {{ slot.startTime }}–{{ slot.endTime }}</span>
                              <app-status-badge [label]="slot.slotKind" tone="info" />
                            </div>
                            <div class="text-sm font-semibold">{{ slot.subjectName }}</div>
                            <div class="text-xs text-[var(--text-muted)]">{{ slot.facultyName ?? 'Staff' }} · {{ slot.roomLabel ?? slot.classroomName ?? 'Room TBD' }}</div>
                          </div>
                        }
                      </div>
                    </div>
                  }
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        }
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="createModalOpen" header="Create Master Timetable" [modal]="true" [style]="{ width: '32rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="newSched.title" placeholder="Timetable Title (e.g. CSE Sem 1 Sec A) *" class="w-full" />
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="newSched.academicYearId" placeholder="Academic Year *" styleClass="w-full" />
            <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="newSched.semesterId" placeholder="Semester *" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="newSched.courseId" placeholder="Course *" styleClass="w-full" />
            <p-select [options]="sections()" optionLabel="name" optionValue="id" [(ngModel)]="newSched.sectionId" placeholder="Section (optional)" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <input type="date" pInputText [(ngModel)]="newSched.effectiveFrom" />
            <input type="date" pInputText [(ngModel)]="newSched.effectiveTo" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="createModalOpen = false" />
            <p-button label="Create Schedule" icon="pi pi-check" (onClick)="createSchedule()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="slotModalOpen" header="Allocate Class / Lab Slot" [modal]="true" [style]="{ width: '36rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <div class="grid grid-cols-3 gap-2">
            <p-select [options]="weekDays" [(ngModel)]="slotForm.dayOfWeek" styleClass="w-full" />
            <input type="time" pInputText [(ngModel)]="slotForm.startTime" />
            <input type="time" pInputText [(ngModel)]="slotForm.endTime" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="slotKinds" [(ngModel)]="slotForm.slotKind" styleClass="w-full" />
            <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="slotForm.subjectId" (ngModelChange)="onSubjectPicked()" placeholder="Subject" styleClass="w-full" />
          </div>
          <input pInputText [(ngModel)]="slotForm.subjectName" placeholder="Subject / Session Title *" class="w-full" />
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="slotForm.facultyMemberId" placeholder="Faculty Instructor" styleClass="w-full" />
            <p-select [options]="classrooms()" optionLabel="name" optionValue="id" [(ngModel)]="slotForm.classroomId" placeholder="Room / Laboratory" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3 items-center">
            <div class="flex items-center gap-2">
              <p-checkbox [(ngModel)]="slotForm.isLabSession" [binary]="true" inputId="slot-lab" />
              <label for="slot-lab" class="text-xs text-[var(--text-secondary)]">Lab / Practical Session</label>
            </div>
            <input pInputText [(ngModel)]="slotForm.labBatchLabel" placeholder="Lab Batch (e.g. Batch B1)" class="w-full" />
          </div>

          <div class="flex items-center justify-between gap-2 pt-1">
            <p-button label="Run Conflict Check" icon="pi pi-shield" severity="secondary" [outlined]="true" size="small" (onClick)="runConflictCheck()" />
          </div>

          @if (slotConflicts().length > 0) {
            <div class="space-y-1.5 rounded-xl border border-amber-500/40 bg-amber-500/10 p-3 text-xs">
              @for (c of slotConflicts(); track $index) {
                <div [class]="c.severity === 'Error' ? 'text-rose-600 dark:text-rose-300 font-semibold' : 'text-amber-700 dark:text-amber-300'">
                  [{{ c.severity }}] {{ c.conflictType }}: {{ c.message }}
                </div>
              }
            </div>
          }

          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="slotModalOpen = false" />
            <p-button label="Allocate Slot" icon="pi pi-check" (onClick)="saveSlot()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="subModalOpen" header="Assign Substitute Faculty" [modal]="true" [style]="{ width: '30rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <p-select [options]="selectedDetail()?.entries ?? []" optionLabel="subjectName" optionValue="id" [(ngModel)]="subForm.timetableEntryId" placeholder="Timetable Slot *" styleClass="w-full" />
          <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="subForm.substituteFacultyId" placeholder="Substitute Faculty *" styleClass="w-full" />
          <input type="date" pInputText [(ngModel)]="subForm.substitutionDate" class="w-full" />
          <p-select [options]="classrooms()" optionLabel="name" optionValue="id" [(ngModel)]="subForm.overrideClassroomId" placeholder="Override Room (optional)" styleClass="w-full" />
          <textarea pTextarea rows="2" [(ngModel)]="subForm.reason" placeholder="Reason for substitution *" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="subModalOpen = false" />
            <p-button label="Save Substitution" icon="pi pi-check" (onClick)="saveSubstitution()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class TimetableBuilderPage implements OnInit {
  private readonly api = inject(TimetableAttendanceApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly facultyApi = inject(FacultyApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected activeTab = 'grid';
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly schedules = signal<TimetableScheduleListItem[]>([]);
  protected readonly selectedDetail = signal<TimetableScheduleDetail | null>(null);
  protected readonly availabilitySlots = signal<FacultyAvailabilitySlot[]>([]);
  protected readonly roomAvailability = signal<RoomAvailability[]>([]);
  protected readonly slotConflicts = signal<TimetableConflict[]>([]);
  protected readonly resolvedView = signal<ResolvedTimetableView | null>(null);

  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly sections = signal<Section[]>([]);
  protected readonly subjects = signal<Subject[]>([]);
  protected readonly classrooms = signal<Classroom[]>([]);
  protected readonly facultyList = signal<FacultyListItem[]>([]);

  protected selectedScheduleId: string | null = null;
  protected readonly weekDays = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  protected readonly slotKinds: TimetableSlotKind[] = ['Lecture', 'Lab', 'Tutorial', 'Practical', 'Seminar', 'Break'];

  protected createModalOpen = false;
  protected slotModalOpen = false;
  protected subModalOpen = false;

  protected newSched = {
    title: '',
    academicYearId: '',
    semesterId: '',
    courseId: '',
    sectionId: null as string | null,
    effectiveFrom: new Date().toISOString().slice(0, 10),
    effectiveTo: ''
  };

  protected slotForm = {
    dayOfWeek: 'Monday',
    startTime: '09:00',
    endTime: '10:00',
    slotKind: 'Lecture' as TimetableSlotKind,
    subjectId: null as string | null,
    subjectName: '',
    facultyMemberId: null as string | null,
    classroomId: null as string | null,
    isLabSession: false,
    labBatchLabel: ''
  };

  protected roomProbe = { dayOfWeek: 'Monday', startTime: '09:00', endTime: '10:00' };
  protected availForm = {
    facultyMemberId: '',
    dayOfWeek: 'Monday',
    startTime: '14:00',
    endTime: '16:00',
    isAvailable: false,
    preferenceNote: ''
  };

  protected subForm = {
    timetableEntryId: '',
    substituteFacultyId: '',
    substitutionDate: new Date().toISOString().slice(0, 10),
    overrideClassroomId: null as string | null,
    reason: ''
  };

  protected roleViewMode: 'Faculty' | 'Student' = 'Faculty';
  protected roleViewTargetId: string | null = null;

  protected readonly publishedCount = computed(() =>
    this.schedules().filter((s) => s.status === 'Published').length
  );

  protected readonly entriesByDay = computed<Record<string, TimetableEntry[]>>(() => {
    const grouped: Record<string, TimetableEntry[]> = {};
    this.weekDays.forEach((d) => (grouped[d] = []));
    for (const entry of this.selectedDetail()?.entries ?? []) {
      if (!grouped[entry.dayOfWeek]) grouped[entry.dayOfWeek] = [];
      grouped[entry.dayOfWeek].push(entry);
    }
    return grouped;
  });

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async onCollegeChanged(): Promise<void> {
    this.selectedScheduleId = null;
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const [scheds, avail, ay, sem, crs, br, sec, sub, rooms, fac] = await Promise.all([
        firstValueFrom(this.api.getSchedules({ collegeId, pageSize: 50 })),
        firstValueFrom(this.api.getFacultyAvailability(collegeId)),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getCourses({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getBranches({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSections({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSubjects({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getClassrooms({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.facultyApi.getFaculty({ collegeId, pageSize: 100 }))
      ]);

      this.schedules.set(scheds.items);
      this.availabilitySlots.set(avail);
      this.academicYears.set(ay.items);
      this.semesters.set(sem.items);
      this.courses.set(crs.items);
      this.branches.set(br.items);
      this.sections.set(sec.items);
      this.subjects.set(sub.items);
      this.classrooms.set(rooms.items);
      this.facultyList.set(fac.items);

      if (!this.selectedScheduleId && scheds.items.length > 0) {
        this.selectedScheduleId = scheds.items[0].id;
      }
      if (this.selectedScheduleId) {
        await this.loadDetail();
      } else {
        this.selectedDetail.set(null);
      }
      await this.loadRoomAvailability();
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadDetail(): Promise<void> {
    if (!this.selectedScheduleId) {
      this.selectedDetail.set(null);
      return;
    }
    const detail = await firstValueFrom(
      this.api.getScheduleDetail(this.selectedScheduleId, this.context.selectedCollegeId())
    );
    this.selectedDetail.set(detail);
  }

  async loadRoomAvailability(): Promise<void> {
    const rooms = await firstValueFrom(
      this.api.getRoomAvailability(
        this.context.selectedCollegeId(),
        this.roomProbe.dayOfWeek,
        this.roomProbe.startTime,
        this.roomProbe.endTime
      )
    );
    this.roomAvailability.set(rooms);
  }

  async createSchedule(): Promise<void> {
    if (!this.newSched.title || !this.newSched.academicYearId || !this.newSched.semesterId || !this.newSched.courseId) {
      this.toast.warn('Missing fields', 'Title, Academic Year, Semester, and Course are required.');
      return;
    }
    try {
      const created = await firstValueFrom(
        this.api.createSchedule({
          collegeId: this.context.selectedCollegeId(),
          title: this.newSched.title,
          academicYearId: this.newSched.academicYearId,
          semesterId: this.newSched.semesterId,
          courseId: this.newSched.courseId,
          sectionId: this.newSched.sectionId,
          effectiveFrom: this.newSched.effectiveFrom,
          effectiveTo: this.newSched.effectiveTo || null
        })
      );
      this.createModalOpen = false;
      this.selectedScheduleId = created.id;
      this.toast.success('Timetable Created', `${created.code} ready for slot allocation.`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Create Failed', parseApiError(err).detail);
    }
  }

  openAddSlotModal(): void {
    this.slotConflicts.set([]);
    this.slotModalOpen = true;
  }

  onSubjectPicked(): void {
    const subj = this.subjects().find((s) => s.id === this.slotForm.subjectId);
    if (subj) {
      this.slotForm.subjectName = subj.name;
      if (subj.subjectType === 'Lab' || subj.subjectType === 'Practical') {
        this.slotForm.slotKind = 'Lab';
        this.slotForm.isLabSession = true;
      }
    }
  }

  async runConflictCheck(): Promise<void> {
    if (!this.selectedScheduleId) return;
    try {
      const conflicts = await firstValueFrom(
        this.api.checkConflicts({
          collegeId: this.context.selectedCollegeId(),
          timetableScheduleId: this.selectedScheduleId,
          dayOfWeek: this.slotForm.dayOfWeek,
          startTime: this.slotForm.startTime,
          endTime: this.slotForm.endTime,
          slotKind: this.slotForm.slotKind,
          facultyMemberId: this.slotForm.facultyMemberId,
          classroomId: this.slotForm.classroomId,
          isLabSession: this.slotForm.isLabSession
        })
      );
      this.slotConflicts.set(conflicts);
      if (conflicts.length === 0) {
        this.toast.success('No Conflicts', 'Faculty, room/lab, and section are all available.');
      }
    } catch (err) {
      this.toast.error('Conflict Check Failed', parseApiError(err).detail);
    }
  }

  async saveSlot(): Promise<void> {
    if (!this.selectedScheduleId || !this.slotForm.subjectName) return;
    try {
      await firstValueFrom(
        this.api.addEntry(this.selectedScheduleId, {
          collegeId: this.context.selectedCollegeId(),
          dayOfWeek: this.slotForm.dayOfWeek,
          startTime: this.slotForm.startTime,
          endTime: this.slotForm.endTime,
          slotKind: this.slotForm.slotKind,
          subjectId: this.slotForm.subjectId,
          subjectName: this.slotForm.subjectName,
          facultyMemberId: this.slotForm.facultyMemberId,
          classroomId: this.slotForm.classroomId,
          isLabSession: this.slotForm.isLabSession,
          labBatchLabel: this.slotForm.labBatchLabel || null
        })
      );
      this.slotModalOpen = false;
      this.toast.success('Slot Added', 'Timetable slot allocated successfully.');
      await this.loadDetail();
    } catch (err) {
      this.toast.error('Allocation Conflict', parseApiError(err).detail);
    }
  }

  async removeEntry(entryId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.deleteEntry(entryId, this.context.selectedCollegeId()));
      this.toast.success('Removed', 'Timetable slot removed.');
      await this.loadDetail();
    } catch (err) {
      this.toast.error('Delete Failed', parseApiError(err).detail);
    }
  }

  async publishSchedule(): Promise<void> {
    if (!this.selectedScheduleId) return;
    try {
      await firstValueFrom(
        this.api.publishSchedule(this.selectedScheduleId, {
          collegeId: this.context.selectedCollegeId(),
          syncToPortals: true
        })
      );
      this.toast.success('Published', 'Timetable published and synchronized to Student & Faculty portals.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Publish Failed', parseApiError(err).detail);
    }
  }

  async createNewVersion(): Promise<void> {
    if (!this.selectedScheduleId) return;
    try {
      await firstValueFrom(
        this.api.createNewVersion(this.selectedScheduleId, {
          collegeId: this.context.selectedCollegeId()
        })
      );
      this.toast.success('New Draft Version', 'Branched a new editable version from the current schedule.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Version Failed', parseApiError(err).detail);
    }
  }

  openSubModal(): void {
    const entries = this.selectedDetail()?.entries ?? [];
    if (entries.length > 0 && !this.subForm.timetableEntryId) {
      this.subForm.timetableEntryId = entries[0].id;
    }
    this.subModalOpen = true;
  }

  async saveSubstitution(): Promise<void> {
    if (!this.selectedScheduleId || !this.subForm.timetableEntryId || !this.subForm.substituteFacultyId || !this.subForm.reason) {
      this.toast.warn('Missing details', 'Slot, substitute faculty, and reason are required.');
      return;
    }
    try {
      await firstValueFrom(
        this.api.createSubstitution({
          collegeId: this.context.selectedCollegeId(),
          timetableScheduleId: this.selectedScheduleId,
          timetableEntryId: this.subForm.timetableEntryId,
          substitutionDate: this.subForm.substitutionDate,
          substituteFacultyId: this.subForm.substituteFacultyId,
          overrideClassroomId: this.subForm.overrideClassroomId,
          reason: this.subForm.reason
        })
      );
      this.subModalOpen = false;
      this.toast.success('Substitute Assigned', 'Faculty substitution recorded without conflicts.');
      await this.loadDetail();
    } catch (err) {
      this.toast.error('Substitution Failed', parseApiError(err).detail);
    }
  }

  async saveAvailability(): Promise<void> {
    if (!this.availForm.facultyMemberId) return;
    try {
      await firstValueFrom(
        this.api.upsertFacultyAvailability({
          collegeId: this.context.selectedCollegeId(),
          ...this.availForm
        })
      );
      this.toast.success('Saved', 'Faculty availability window updated.');
      await this.loadAll();
    } catch (err) {
      this.toast.error('Save Failed', parseApiError(err).detail);
    }
  }

  async deleteAvailability(id: string): Promise<void> {
    await firstValueFrom(this.api.deleteFacultyAvailability(id, this.context.selectedCollegeId()));
    await this.loadAll();
  }

  async loadRoleView(): Promise<void> {
    const cid = this.context.selectedCollegeId();
    const res =
      this.roleViewMode === 'Faculty'
        ? await firstValueFrom(this.api.getFacultyTimetableView(cid, this.roleViewTargetId))
        : await firstValueFrom(this.api.getStudentTimetableView(cid, null));
    this.resolvedView.set(res);
  }

  protected statusTone(status: string): BadgeTone {
    switch (status) {
      case 'Published':
        return 'success';
      case 'Draft':
        return 'warning';
      default:
        return 'neutral';
    }
  }
}
