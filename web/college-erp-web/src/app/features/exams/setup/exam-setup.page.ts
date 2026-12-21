import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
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
import { AcademicYear, Classroom, Course, Semester, Subject } from '@core/admin/admin.models';
import { ExamsApiService } from '@core/exams/exams-api.service';
import {
  ExamCategory,
  ExamCycleDetail,
  ExamCycleListItem,
  ExamHallTicket,
  ExamTypeConfig,
  GradingSystem,
  HallTicketSettings,
  HallTicketTemplateKind,
  QuestionBankItem,
  QuestionDifficulty,
  QuestionPaper,
  QuestionType
} from '@core/exams/exams.models';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import { FacultyListItem } from '@core/faculty/faculty.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { DEFAULT_HALL_TICKET_SETTINGS } from '@shared/documents/official-document.templates';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-exam-setup-page',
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
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Scheduling, Halls, Seating & Question Papers"
        title="Examination Setup Studio"
        subtitle="Configure grading scales, exam types, exam timetables, hall & invigilator allocations, automated seating plans, hall tickets, and moderated question papers."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="New Exam Cycle" icon="pi pi-plus" size="small" (onClick)="cycleModalOpen = true" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && cycles().length === 0 && gradingSystems().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        <p-tabs [(value)]="activeTab">
          <p-tablist>
            <p-tab value="schedule">Cycles, Timetable, Halls & Tickets</p-tab>
            <p-tab value="questions">Question Bank & Papers ({{ papers().length }})</p-tab>
            <p-tab value="config">Grading Systems & Exam Types</p-tab>
          </p-tablist>

          <p-tabpanels>
            <p-tabpanel value="schedule">
              <div class="space-y-4 pt-2">
                <div class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
                  <div class="flex flex-wrap items-center gap-3">
                    <label for="ex-cycle-sel" class="text-xs font-semibold uppercase tracking-wide text-[var(--text-muted)]">Exam Cycle</label>
                    <p-select
                      inputId="ex-cycle-sel"
                      [options]="cycles()"
                      optionLabel="name"
                      optionValue="id"
                      [(ngModel)]="selectedCycleId"
                      (ngModelChange)="loadDetail()"
                      placeholder="Select cycle..."
                      styleClass="w-72"
                    />
                    @if (detail(); as det) {
                      <app-status-badge [label]="det.cycle.status" tone="info" />
                    }
                  </div>
                  @if (detail()) {
                    <div class="flex flex-wrap items-center gap-2">
                      <p-button label="Add Exam Slot" icon="pi pi-calendar-plus" size="small" (onClick)="slotModalOpen = true" />
                      <p-button label="Allocate Hall & Invigilator" icon="pi pi-building" severity="secondary" [outlined]="true" size="small" (onClick)="hallModalOpen = true" />
                      <p-button label="Generate Hall Tickets" icon="pi pi-id-card" severity="success" size="small" (onClick)="issueHallTickets()" />
                    </div>
                  }
                </div>

                @if (detail(); as det) {
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Exam Timetable Slots ({{ det.slots.length }})</h3>
                      @for (sl of det.slots; track sl.id) {
                        <div class="p-3 rounded-xl border border-[var(--border-subtle)] flex flex-wrap items-center justify-between gap-2 text-xs">
                          <div>
                            <div class="font-semibold text-[var(--text-primary)]">{{ sl.subjectCode }} · {{ sl.subjectName }}</div>
                            <div class="text-[var(--text-muted)]">{{ sl.examDate }} {{ sl.startTime }}–{{ sl.endTime }} · Max {{ sl.totalMaxMarks }} (Pass {{ sl.passingMarks }})</div>
                          </div>
                          <div class="flex items-center gap-2">
                            @if (sl.isPracticalExam) {
                              <app-status-badge label="Practical" tone="info" />
                            }
                            <p-button label="Auto Seat Plan" icon="pi pi-th-large" severity="secondary" [outlined]="true" size="small" (onClick)="autoSeat(sl.id)" />
                          </div>
                        </div>
                      }
                    </div>

                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Hall & Invigilator Allocations ({{ det.hallAllocations.length }})</h3>
                      @for (h of det.hallAllocations; track h.id) {
                        <div class="p-3 rounded-xl border border-[var(--border-subtle)] text-xs space-y-1">
                          <div class="flex justify-between">
                            <span class="font-semibold text-[var(--text-primary)]">{{ h.roomLabel }} · {{ h.subjectName }}</span>
                            <span class="font-mono text-[var(--text-muted)]">{{ h.assignedSeatsCount }} / {{ h.allocatedCapacity }} seats</span>
                          </div>
                          <div class="text-[var(--text-muted)]">
                            Chief: {{ h.chiefInvigilatorName ?? 'Unassigned' }} · Asst: {{ h.assistantInvigilatorName ?? 'None' }}
                          </div>
                        </div>
                      }

                      <div class="flex flex-wrap items-center justify-between gap-2 pt-2">
                        <h4 class="text-xs font-semibold uppercase tracking-wide text-[var(--text-muted)] m-0">
                          Issued Hall Tickets ({{ det.hallTickets.length }}) · Seats Assigned ({{ det.seatAssignments.length }})
                        </h4>
                        <div class="flex flex-wrap items-center gap-1.5">
                          <p-select
                            [options]="ticketTemplates"
                            optionLabel="label"
                            optionValue="value"
                            [(ngModel)]="selectedTemplate"
                            styleClass="w-44 text-xs"
                          />
                          <p-button label="Settings" icon="pi pi-sliders-h" size="small" severity="secondary" [outlined]="true" (onClick)="settingsModalOpen = true" />
                          @if (det.hallTickets.length > 0) {
                            <p-button label="Print All A4" icon="pi pi-print" size="small" severity="secondary" (onClick)="printAllHallTickets()" />
                          }
                        </div>
                      </div>
                      <div class="max-h-64 overflow-y-auto space-y-1.5">
                        @for (ht of det.hallTickets; track ht.id) {
                          <div class="p-2.5 rounded-lg bg-[var(--surface-muted)]/40 flex flex-wrap items-center justify-between gap-2 text-xs">
                            <div>
                              <span class="font-mono font-semibold">{{ ht.ticketNumber }}</span>
                              <span class="text-[var(--text-muted)]"> · {{ ht.studentName }} ({{ ht.attendancePercentageAtIssue }}% · v{{ ht.documentVersion ?? 1 }})</span>
                              @if (ht.isPostExamIssue) {
                                <span class="ml-1 text-[10px] font-semibold text-amber-600">Post-Exam Issue</span>
                              }
                            </div>
                            <div class="flex flex-wrap items-center gap-1.5">
                              @if (ht.isRevoked) {
                                <app-status-badge label="Revoked" tone="danger" />
                              } @else {
                                <app-status-badge [label]="ht.isEligible ? 'Eligible' : 'Withheld'" [tone]="ht.isEligible ? 'success' : 'danger'" />
                              }
                              <p-button label="Print" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" (onClick)="printSingleTicket(ht)" />
                              <p-button label="Reissue" icon="pi pi-refresh" size="small" severity="info" [text]="true" (onClick)="reissueTicket(ht)" />
                              @if (!ht.isRevoked) {
                                <p-button label="Revoke" icon="pi pi-ban" size="small" severity="danger" [text]="true" (onClick)="revokeTicket(ht)" />
                              }
                            </div>
                          </div>
                        }
                      </div>
                    </div>
                  </div>
                }
              </div>
            </p-tabpanel>

            <p-tabpanel value="questions">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-5 pt-2">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Question Bank ({{ questionBank().length }})</h3>
                    <p-button label="Add Question" icon="pi pi-plus" size="small" (onClick)="qbModalOpen = true" />
                  </div>
                  @for (q of questionBank(); track q.id) {
                    <div class="p-3 rounded-xl border border-[var(--border-subtle)] text-xs space-y-1">
                      <div class="flex items-center justify-between">
                        <span class="font-semibold text-[var(--text-primary)]">{{ q.subjectCode }} · {{ q.unitOrTopic }} ({{ q.marks }}m)</span>
                        <app-status-badge [label]="q.difficulty" [tone]="q.difficulty === 'Hard' ? 'danger' : q.difficulty === 'Medium' ? 'warning' : 'success'" />
                      </div>
                      <div class="text-[var(--text-secondary)]">{{ q.questionText }}</div>
                    </div>
                  }
                </div>

                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Question Papers ({{ papers().length }})</h3>
                    <p-button label="Compose Paper" icon="pi pi-file" size="small" (onClick)="paperModalOpen = true" />
                  </div>
                  @for (p of papers(); track p.id) {
                    <div class="p-3 rounded-xl border border-[var(--border-subtle)] text-xs space-y-2">
                      <div class="flex items-center justify-between">
                        <span class="font-semibold text-[var(--text-primary)]">{{ p.paperCode }} · {{ p.title }} ({{ p.totalMarks }}m)</span>
                        <app-status-badge [label]="p.status" [tone]="p.status === 'Locked' || p.status === 'Approved' ? 'success' : 'warning'" />
                      </div>
                      <div class="flex flex-wrap gap-1.5">
                        @if (p.status === 'Draft') {
                          <p-button label="Moderate" size="small" severity="secondary" [outlined]="true" (onClick)="advancePaper(p.id, 'moderate')" />
                        }
                        @if (p.status === 'Draft' || p.status === 'Moderated') {
                          <p-button label="Approve" size="small" severity="success" [outlined]="true" (onClick)="advancePaper(p.id, 'approve')" />
                        }
                        @if (p.status === 'Approved') {
                          <p-button label="Lock Paper" size="small" severity="warn" (onClick)="advancePaper(p.id, 'lock')" />
                        }
                      </div>
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <p-tabpanel value="config">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-5 pt-2">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Grading Systems ({{ gradingSystems().length }})</h3>
                    <p-button label="New Grading Scale" icon="pi pi-plus" size="small" (onClick)="gradingModalOpen = true" />
                  </div>
                  @for (g of gradingSystems(); track g.id) {
                    <div class="p-3.5 rounded-xl border border-[var(--border-subtle)] space-y-1.5 text-xs">
                      <div class="flex items-center justify-between">
                        <span class="font-semibold text-[var(--text-primary)]">{{ g.code }} · {{ g.name }} ({{ g.scaleMaxPoints }} pt scale)</span>
                        @if (g.isDefault) {
                          <app-status-badge label="Default" tone="success" />
                        }
                      </div>
                      <div class="text-[var(--text-muted)]">
                        @for (b of g.bands; track b.id) {
                          <span class="mr-2">{{ b.letterGrade }} ({{ b.minPercentage }}–{{ b.maxPercentage }}%: {{ b.gradePoints }})</span>
                        }
                      </div>
                    </div>
                  }
                </div>

                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Exam Types ({{ examTypes().length }})</h3>
                    <p-button label="New Exam Type" icon="pi pi-plus" size="small" (onClick)="typeModalOpen = true" />
                  </div>
                  @for (t of examTypes(); track t.id) {
                    <div class="p-3 rounded-xl border border-[var(--border-subtle)] text-xs flex items-center justify-between">
                      <div>
                        <div class="font-semibold text-[var(--text-primary)]">{{ t.code }} · {{ t.name }}</div>
                        <div class="text-[var(--text-muted)]">Int {{ t.defaultInternalMaxMarks }} + Ext {{ t.defaultExternalMaxMarks }} + Prac {{ t.defaultPracticalMaxMarks }}</div>
                      </div>
                      <app-status-badge [label]="t.category" tone="info" />
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="gradingModalOpen" header="Create Default 10-Point Grading Scale" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="gradingForm.code" placeholder="Scale Code (e.g. CBCS-10) *" class="w-full" />
          <input pInputText [(ngModel)]="gradingForm.name" placeholder="Scale Name *" class="w-full" />
          <p class="text-xs text-[var(--text-muted)] m-0">Creates standard O (10), A+ (9), A (8), B+ (7), B (6), C (5), P (4), F (0) grading bands.</p>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="gradingModalOpen = false" />
            <p-button label="Create Scale" icon="pi pi-check" (onClick)="saveDefaultGrading()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="typeModalOpen" header="Create Exam Type" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="typeForm.code" placeholder="Code (e.g. ENDSEM) *" class="w-full" />
          <input pInputText [(ngModel)]="typeForm.name" placeholder="Name *" class="w-full" />
          <p-select [options]="examCategories" [(ngModel)]="typeForm.category" styleClass="w-full" />
          <div class="grid grid-cols-3 gap-2">
            <div><label for="et-i" class="text-[11px] text-[var(--text-muted)]">Internal</label><input id="et-i" type="number" pInputText [(ngModel)]="typeForm.defaultInternalMaxMarks" class="w-full" /></div>
            <div><label for="et-e" class="text-[11px] text-[var(--text-muted)]">External</label><input id="et-e" type="number" pInputText [(ngModel)]="typeForm.defaultExternalMaxMarks" class="w-full" /></div>
            <div><label for="et-p" class="text-[11px] text-[var(--text-muted)]">Practical</label><input id="et-p" type="number" pInputText [(ngModel)]="typeForm.defaultPracticalMaxMarks" class="w-full" /></div>
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="typeModalOpen = false" />
            <p-button label="Save Type" icon="pi pi-check" (onClick)="saveExamType()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="cycleModalOpen" header="Create Examination Cycle" [modal]="true" [style]="{ width: '34rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <input pInputText [(ngModel)]="cycleForm.name" placeholder="Cycle Name (e.g. Fall 2026 End-Semester) *" class="w-full" />
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="cycleForm.academicYearId" placeholder="Academic Year *" styleClass="w-full" />
            <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="cycleForm.semesterId" placeholder="Semester *" styleClass="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="cycleForm.courseId" placeholder="Course *" styleClass="w-full" />
            <p-select [options]="examTypes()" optionLabel="name" optionValue="id" [(ngModel)]="cycleForm.examTypeConfigId" placeholder="Exam Type *" styleClass="w-full" />
          </div>
          <p-select [options]="gradingSystems()" optionLabel="name" optionValue="id" [(ngModel)]="cycleForm.gradingSystemId" placeholder="Grading System *" styleClass="w-full" />
          <div class="grid grid-cols-2 gap-3">
            <input type="date" pInputText [(ngModel)]="cycleForm.startDate" />
            <input type="date" pInputText [(ngModel)]="cycleForm.endDate" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="cycleModalOpen = false" />
            <p-button label="Create Cycle" icon="pi pi-check" (onClick)="saveCycle()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="slotModalOpen" header="Schedule Subject Exam Slot" [modal]="true" [style]="{ width: '34rem', maxWidth: '95vw' }">
        <div class="space-y-3">
          <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="slotForm.subjectId" placeholder="Subject *" styleClass="w-full" />
          <div class="grid grid-cols-3 gap-2">
            <input type="date" pInputText [(ngModel)]="slotForm.examDate" />
            <input type="time" pInputText [(ngModel)]="slotForm.startTime" />
            <input type="time" pInputText [(ngModel)]="slotForm.endTime" />
          </div>
          <div class="grid grid-cols-4 gap-2">
            <div><label for="sl-i" class="text-[11px] text-[var(--text-muted)]">Internal</label><input id="sl-i" type="number" pInputText [(ngModel)]="slotForm.internalMaxMarks" class="w-full" /></div>
            <div><label for="sl-e" class="text-[11px] text-[var(--text-muted)]">External</label><input id="sl-e" type="number" pInputText [(ngModel)]="slotForm.externalMaxMarks" class="w-full" /></div>
            <div><label for="sl-p" class="text-[11px] text-[var(--text-muted)]">Practical</label><input id="sl-p" type="number" pInputText [(ngModel)]="slotForm.practicalMaxMarks" class="w-full" /></div>
            <div><label for="sl-pass" class="text-[11px] text-[var(--text-muted)]">Pass</label><input id="sl-pass" type="number" pInputText [(ngModel)]="slotForm.passingMarks" class="w-full" /></div>
          </div>
          <div class="flex items-center gap-2"><p-checkbox [(ngModel)]="slotForm.isPracticalExam" [binary]="true" inputId="sl-prac-flag" /><label for="sl-prac-flag" class="text-xs">Practical / Lab Examination</label></div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="slotModalOpen = false" />
            <p-button label="Add Slot" icon="pi pi-check" (onClick)="saveSlot()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="hallModalOpen" header="Allocate Exam Hall & Invigilators" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="detail()?.slots ?? []" optionLabel="subjectName" optionValue="id" [(ngModel)]="hallForm.examScheduleSlotId" placeholder="Exam Slot *" styleClass="w-full" />
          <p-select [options]="classrooms()" optionLabel="name" optionValue="id" [(ngModel)]="hallForm.classroomId" placeholder="Hall / Classroom *" styleClass="w-full" />
          <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="hallForm.chiefInvigilatorFacultyId" placeholder="Chief Invigilator" styleClass="w-full" />
          <p-select [options]="facultyList()" optionLabel="fullName" optionValue="id" [(ngModel)]="hallForm.assistantInvigilatorFacultyId" placeholder="Assistant Invigilator" styleClass="w-full" />
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="hallModalOpen = false" />
            <p-button label="Allocate Hall" icon="pi pi-check" (onClick)="saveHall()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="qbModalOpen" header="Add Question Bank Item" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="qbForm.subjectId" placeholder="Subject *" styleClass="w-full" />
          <input pInputText [(ngModel)]="qbForm.unitOrTopic" placeholder="Unit / Module Topic *" class="w-full" />
          <textarea pTextarea rows="3" [(ngModel)]="qbForm.questionText" placeholder="Question Text *" class="w-full"></textarea>
          <div class="grid grid-cols-3 gap-2">
            <p-select [options]="questionTypes" [(ngModel)]="qbForm.questionType" styleClass="w-full" />
            <p-select [options]="difficulties" [(ngModel)]="qbForm.difficulty" styleClass="w-full" />
            <input type="number" pInputText [(ngModel)]="qbForm.marks" placeholder="Marks" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="qbModalOpen = false" />
            <p-button label="Save Question" icon="pi pi-check" (onClick)="saveQuestion()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="paperModalOpen" header="Compose Question Paper" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="paperForm.subjectId" placeholder="Subject *" styleClass="w-full" />
          <input pInputText [(ngModel)]="paperForm.paperCode" placeholder="Paper Code (e.g. QP-CS301-A) *" class="w-full" />
          <input pInputText [(ngModel)]="paperForm.title" placeholder="Paper Title *" class="w-full" />
          <div class="grid grid-cols-2 gap-2">
            <input type="number" pInputText [(ngModel)]="paperForm.totalMarks" placeholder="Total Marks" />
            <input type="number" pInputText [(ngModel)]="paperForm.durationMinutes" placeholder="Duration (min)" />
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="paperModalOpen = false" />
            <p-button label="Create Paper" icon="pi pi-check" (onClick)="savePaper()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="settingsModalOpen" header="Hall Ticket Print Settings" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-3 text-xs">
          <div class="grid grid-cols-2 gap-2.5">
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-1" [binary]="true" [(ngModel)]="hallTicketSettings.showInstitutionLogo" /><label for="ht-cfg-1">Show Institution Logo</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-2" [binary]="true" [(ngModel)]="hallTicketSettings.showStudentPhoto" /><label for="ht-cfg-2">Show Student Photo</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-3" [binary]="true" [(ngModel)]="hallTicketSettings.showStudentSignature" /><label for="ht-cfg-3">Show Candidate Signature</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-4" [binary]="true" [(ngModel)]="hallTicketSettings.showAttendance" /><label for="ht-cfg-4">Show Attendance %</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-5" [binary]="true" [(ngModel)]="hallTicketSettings.showEligibilityStatus" /><label for="ht-cfg-5">Show Eligibility Badge</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-6" [binary]="true" [(ngModel)]="hallTicketSettings.showExamCentre" /><label for="ht-cfg-6">Show Exam Centre</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-7" [binary]="true" [(ngModel)]="hallTicketSettings.showReportingTime" /><label for="ht-cfg-7">Show Reporting Time</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-8" [binary]="true" [(ngModel)]="hallTicketSettings.showQRCode" /><label for="ht-cfg-8">Show QR Code</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-9" [binary]="true" [(ngModel)]="hallTicketSettings.showVerificationReference" /><label for="ht-cfg-9">Show Short Verification Ref</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-10" [binary]="true" [(ngModel)]="hallTicketSettings.showFullHash" /><label for="ht-cfg-10">Show Full SHA-256 Hash</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-11" [binary]="true" [(ngModel)]="hallTicketSettings.showInvigilatorSignature" /><label for="ht-cfg-11">Show Invigilator Column</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-12" [binary]="true" [(ngModel)]="hallTicketSettings.showHODSignature" /><label for="ht-cfg-12">Show HOD Signature</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-13" [binary]="true" [(ngModel)]="hallTicketSettings.showControllerSignature" /><label for="ht-cfg-13">Show Controller Signature</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-14" [binary]="true" [(ngModel)]="hallTicketSettings.showOfficialSeal" /><label for="ht-cfg-14">Show Official Seal</label></div>
            <div class="flex items-center gap-2"><p-checkbox inputId="ht-cfg-15" [binary]="true" [(ngModel)]="hallTicketSettings.showWatermark" /><label for="ht-cfg-15">Show Watermark</label></div>
          </div>
          <div>
            <label for="ht-ctrl-title" class="block text-[11px] font-semibold text-[var(--text-muted)] mb-1">Authorized Signatory Title</label>
            <input id="ht-ctrl-title" pInputText [(ngModel)]="hallTicketSettings.controllerTitle" class="w-full" />
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Reset Defaults" severity="secondary" [text]="true" (onClick)="resetHallTicketSettings()" />
            <p-button label="Save Settings" icon="pi pi-check" (onClick)="saveHallTicketSettings()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class ExamSetupPage implements OnInit {
  private readonly api = inject(ExamsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly facultyApi = inject(FacultyApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected activeTab = 'schedule';
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly gradingSystems = signal<GradingSystem[]>([]);
  protected readonly examTypes = signal<ExamTypeConfig[]>([]);
  protected readonly cycles = signal<ExamCycleListItem[]>([]);
  protected readonly detail = signal<ExamCycleDetail | null>(null);
  protected readonly questionBank = signal<QuestionBankItem[]>([]);
  protected readonly papers = signal<QuestionPaper[]>([]);

  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected readonly subjects = signal<Subject[]>([]);
  protected readonly classrooms = signal<Classroom[]>([]);
  protected readonly facultyList = signal<FacultyListItem[]>([]);

  protected selectedCycleId: string | null = null;
  protected cycleModalOpen = false;
  protected slotModalOpen = false;
  protected hallModalOpen = false;
  protected qbModalOpen = false;
  protected paperModalOpen = false;
  protected gradingModalOpen = false;
  protected typeModalOpen = false;
  protected settingsModalOpen = false;

  protected selectedTemplate: HallTicketTemplateKind = 'standard';
  protected readonly ticketTemplates: { label: string; value: HallTicketTemplateKind }[] = [
    { label: 'Standard Hall Ticket', value: 'standard' },
    { label: 'Practical Hall Ticket', value: 'practical' },
    { label: 'Entrance Admit Card', value: 'entrance' }
  ];
  protected hallTicketSettings: HallTicketSettings = this.loadHallTicketSettings();

  protected readonly examCategories: ExamCategory[] = ['InternalAssessment', 'MidTerm', 'EndSemester', 'Practical', 'Viva', 'Supplementary', 'Improvement'];
  protected readonly questionTypes: QuestionType[] = ['ShortAnswer', 'LongAnswer', 'MultipleChoice', 'Numerical', 'CaseStudy', 'PracticalTask'];
  protected readonly difficulties: QuestionDifficulty[] = ['Easy', 'Medium', 'Hard'];

  protected gradingForm = { code: 'CBCS-10', name: '10-Point Relative CBCS' };
  protected typeForm = {
    code: 'ENDSEM',
    name: 'End Semester Theory',
    category: 'EndSemester' as ExamCategory,
    defaultInternalMaxMarks: 30,
    defaultExternalMaxMarks: 70,
    defaultPracticalMaxMarks: 0
  };
  protected cycleForm = {
    name: '',
    academicYearId: '',
    semesterId: '',
    courseId: '',
    examTypeConfigId: '',
    gradingSystemId: '',
    startDate: new Date().toISOString().slice(0, 10),
    endDate: new Date(Date.now() + 14 * 86400000).toISOString().slice(0, 10),
    minimumAttendanceForHallTicket: 75
  };
  protected slotForm = {
    subjectId: '',
    isPracticalExam: false,
    examDate: new Date().toISOString().slice(0, 10),
    startTime: '09:30',
    endTime: '12:30',
    internalMaxMarks: 30,
    externalMaxMarks: 70,
    practicalMaxMarks: 0,
    passingMarks: 40
  };
  protected hallForm = {
    examScheduleSlotId: '',
    classroomId: '',
    chiefInvigilatorFacultyId: null as string | null,
    assistantInvigilatorFacultyId: null as string | null
  };
  protected qbForm = {
    subjectId: '',
    unitOrTopic: '',
    questionText: '',
    questionType: 'LongAnswer' as QuestionType,
    difficulty: 'Medium' as QuestionDifficulty,
    marks: 10
  };
  protected paperForm = {
    subjectId: '',
    paperCode: '',
    title: '',
    totalMarks: 100,
    durationMinutes: 180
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
      const [gs, et, cyc, qb, qp, ay, sem, crs, sub, rooms, fac] = await Promise.all([
        firstValueFrom(this.api.getGradingSystems(collegeId)),
        firstValueFrom(this.api.getExamTypes(collegeId)),
        firstValueFrom(this.api.getExamCycles({ collegeId, pageSize: 50 })),
        firstValueFrom(this.api.getQuestionBank(collegeId)),
        firstValueFrom(this.api.getQuestionPapers(collegeId)),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getCourses({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSubjects({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getClassrooms({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.facultyApi.getFaculty({ collegeId, pageSize: 100 }))
      ]);

      this.gradingSystems.set(gs);
      this.examTypes.set(et);
      this.cycles.set(cyc.items);
      this.questionBank.set(qb);
      this.papers.set(qp);
      this.academicYears.set(ay.items);
      this.semesters.set(sem.items);
      this.courses.set(crs.items);
      this.subjects.set(sub.items);
      this.classrooms.set(rooms.items);
      this.facultyList.set(fac.items);

      if (!this.selectedCycleId && cyc.items.length > 0) {
        this.selectedCycleId = cyc.items[0].id;
      }
      if (this.selectedCycleId) {
        await this.loadDetail();
      } else {
        this.detail.set(null);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadDetail(): Promise<void> {
    if (!this.selectedCycleId) return;
    const det = await firstValueFrom(this.api.getExamCycleDetail(this.selectedCycleId, this.context.selectedCollegeId()));
    this.detail.set(det);
  }

  async saveDefaultGrading(): Promise<void> {
    await firstValueFrom(
      this.api.upsertGradingSystem({
        collegeId: this.context.selectedCollegeId(),
        code: this.gradingForm.code,
        name: this.gradingForm.name,
        scaleMaxPoints: 10,
        passingPercentage: 40,
        passingGradePoints: 4,
        isDefault: true,
        bands: [
          { letterGrade: 'O', minPercentage: 90, maxPercentage: 100, gradePoints: 10, isPassingGrade: true, performanceLabel: 'Outstanding', displayOrder: 1 },
          { letterGrade: 'A+', minPercentage: 80, maxPercentage: 89.99, gradePoints: 9, isPassingGrade: true, performanceLabel: 'Excellent', displayOrder: 2 },
          { letterGrade: 'A', minPercentage: 70, maxPercentage: 79.99, gradePoints: 8, isPassingGrade: true, performanceLabel: 'Very Good', displayOrder: 3 },
          { letterGrade: 'B+', minPercentage: 60, maxPercentage: 69.99, gradePoints: 7, isPassingGrade: true, performanceLabel: 'Good', displayOrder: 4 },
          { letterGrade: 'B', minPercentage: 50, maxPercentage: 59.99, gradePoints: 6, isPassingGrade: true, performanceLabel: 'Above Average', displayOrder: 5 },
          { letterGrade: 'P', minPercentage: 40, maxPercentage: 49.99, gradePoints: 4, isPassingGrade: true, performanceLabel: 'Pass', displayOrder: 6 },
          { letterGrade: 'F', minPercentage: 0, maxPercentage: 39.99, gradePoints: 0, isPassingGrade: false, performanceLabel: 'Fail', displayOrder: 7 }
        ]
      })
    );
    this.gradingModalOpen = false;
    this.toast.success('Grading System Saved', '10-point grading bands configured.');
    await this.loadAll();
  }

  async saveExamType(): Promise<void> {
    await firstValueFrom(
      this.api.createExamType({
        collegeId: this.context.selectedCollegeId(),
        ...this.typeForm,
        defaultWeightagePercentage: 100,
        passingPercentage: 40,
        requiresHallTicket: true,
        allowsRevaluation: true
      })
    );
    this.typeModalOpen = false;
    this.toast.success('Exam Type Saved', `${this.typeForm.name} ready.`);
    await this.loadAll();
  }

  async saveCycle(): Promise<void> {
    const det = await firstValueFrom(this.api.createExamCycle({ collegeId: this.context.selectedCollegeId(), ...this.cycleForm }));
    this.cycleModalOpen = false;
    this.selectedCycleId = det.cycle.id;
    this.toast.success('Cycle Created', `${det.cycle.code} scheduled.`);
    await this.loadAll();
  }

  async saveSlot(): Promise<void> {
    if (!this.selectedCycleId) return;
    await firstValueFrom(this.api.createSlot(this.selectedCycleId, { collegeId: this.context.selectedCollegeId(), ...this.slotForm }));
    this.slotModalOpen = false;
    this.toast.success('Slot Scheduled', 'Subject added to exam timetable and synced to student portal.');
    await this.loadDetail();
  }

  async saveHall(): Promise<void> {
    if (!this.selectedCycleId) return;
    try {
      await firstValueFrom(this.api.allocateHall(this.selectedCycleId, { collegeId: this.context.selectedCollegeId(), ...this.hallForm }));
      this.hallModalOpen = false;
      this.toast.success('Hall Allocated', 'Exam hall and invigilator duties assigned cleanly.');
      await this.loadDetail();
    } catch (err) {
      this.toast.error('Hall Conflict', parseApiError(err).detail);
    }
  }

  async autoSeat(slotId: string): Promise<void> {
    if (!this.selectedCycleId) return;
    try {
      const seats = await firstValueFrom(this.api.generateSeating(this.selectedCycleId, { collegeId: this.context.selectedCollegeId(), examScheduleSlotId: slotId }));
      this.toast.success('Seating Generated', `${seats.length} seat assignment(s) generated.`);
      await this.loadDetail();
    } catch (err) {
      this.toast.error('Seating Failed', parseApiError(err).detail);
    }
  }

  async issueHallTickets(): Promise<void> {
    if (!this.selectedCycleId) return;
    const tks = await firstValueFrom(this.api.generateHallTickets(this.selectedCycleId, { collegeId: this.context.selectedCollegeId() }));
    this.toast.success('Hall Tickets Generated', `${tks.length} hall ticket(s) evaluated & issued.`);
    await this.loadDetail();
  }

  async saveQuestion(): Promise<void> {
    await firstValueFrom(this.api.createQuestionBankItem({ collegeId: this.context.selectedCollegeId(), ...this.qbForm }));
    this.qbModalOpen = false;
    this.toast.success('Added', 'Question added to subject bank.');
    await this.loadAll();
  }

  async savePaper(): Promise<void> {
    const items = this.questionBank()
      .filter((q) => q.subjectId === this.paperForm.subjectId)
      .slice(0, 5)
      .map((q) => ({ questionBankItemId: q.id, sectionLabel: 'Section A', allocatedMarks: q.marks, isCompulsory: true }));
    await firstValueFrom(
      this.api.createQuestionPaper({
        collegeId: this.context.selectedCollegeId(),
        examCycleId: this.selectedCycleId,
        ...this.paperForm,
        items
      })
    );
    this.paperModalOpen = false;
    this.toast.success('Paper Created', 'Question paper created in Draft status.');
    await this.loadAll();
  }

  async advancePaper(paperId: string, action: 'moderate' | 'approve' | 'lock'): Promise<void> {
    await firstValueFrom(this.api.advancePaperStatus(paperId, action, this.context.selectedCollegeId()));
    this.toast.success('Paper Updated', `Question paper transitioned (${action}).`);
    await this.loadAll();
  }

  printSingleTicket(ticket: ExamHallTicket): void {
    this.officialDocs.openHallTicket(ticket, undefined, {
      template: this.selectedTemplate,
      settings: this.hallTicketSettings
    });
  }

  printAllHallTickets(): void {
    const det = this.detail();
    if (!det || det.hallTickets.length === 0) return;
    this.officialDocs.openBulkHallTickets(det.hallTickets, det.cycle.name, undefined, {
      template: this.selectedTemplate,
      settings: this.hallTicketSettings
    });
  }

  async reissueTicket(ticket: ExamHallTicket): Promise<void> {
    if (!this.selectedCycleId) return;
    try {
      const updated = await firstValueFrom(
        this.api.reissueHallTicket(this.selectedCycleId, ticket.id, {
          collegeId: this.context.selectedCollegeId(),
          enforceAttendanceThreshold: true,
          reason: 'Reissued by Examination Office'
        })
      );
      this.toast.success('Hall Ticket Reissued', `${updated.ticketNumber} updated to v${updated.documentVersion ?? 2}.`);
      await this.loadDetail();
    } catch (err) {
      this.toast.error('Reissue Failed', parseApiError(err).detail);
    }
  }

  async revokeTicket(ticket: ExamHallTicket): Promise<void> {
    if (!this.selectedCycleId) return;
    try {
      const updated = await firstValueFrom(
        this.api.revokeHallTicket(this.selectedCycleId, ticket.id, {
          collegeId: this.context.selectedCollegeId(),
          reason: 'Revoked by Examination Controller'
        })
      );
      this.toast.warn('Hall Ticket Revoked', `${updated.ticketNumber} has been marked revoked.`);
      await this.loadDetail();
    } catch (err) {
      this.toast.error('Revoke Failed', parseApiError(err).detail);
    }
  }

  saveHallTicketSettings(): void {
    try {
      if (typeof localStorage !== 'undefined') {
        localStorage.setItem('collegeerp.hallTicketSettings', JSON.stringify(this.hallTicketSettings));
      }
    } catch {
      // ignore storage errors
    }
    this.settingsModalOpen = false;
    this.toast.success('Settings Saved', 'Hall ticket layout preferences updated.');
  }

  resetHallTicketSettings(): void {
    this.hallTicketSettings = { ...DEFAULT_HALL_TICKET_SETTINGS };
    try {
      if (typeof localStorage !== 'undefined') {
        localStorage.removeItem('collegeerp.hallTicketSettings');
      }
    } catch {
      // ignore storage errors
    }
  }

  private loadHallTicketSettings(): HallTicketSettings {
    try {
      if (typeof localStorage !== 'undefined') {
        const raw = localStorage.getItem('collegeerp.hallTicketSettings');
        if (raw) return { ...DEFAULT_HALL_TICKET_SETTINGS, ...JSON.parse(raw) };
      }
    } catch {
      // ignore malformed JSON
    }
    return { ...DEFAULT_HALL_TICKET_SETTINGS };
  }
}
