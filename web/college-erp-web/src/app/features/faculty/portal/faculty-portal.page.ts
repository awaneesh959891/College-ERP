import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ProgressBarModule } from 'primeng/progressbar';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import {
  ClassAttendanceSession,
  FacultyLeaveType,
  FacultyListItem,
  FacultyPortalDashboard,
  FacultyStudentAssignment,
  FacultyStudentListItem,
  FacultySubjectAllocation,
  StudentSessionAttendanceStatus
} from '@core/faculty/faculty.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-faculty-portal-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    ProgressBarModule,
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
        eyebrow="Teaching & Academic Workspace"
        title="Faculty Portal Dashboard"
        subtitle="Today's classes, weekly timetable, assigned subjects, student rosters, class attendance entry, assignments, exam duties, marks entry, leaves & academic calendar."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canPreviewDirectory() && directoryFaculty().length > 0) {
            <label for="fp-picker" class="sr-only">Preview faculty portal</label>
            <p-select
              inputId="fp-picker"
              [options]="directoryFaculty()"
              optionLabel="fullName"
              optionValue="id"
              [(ngModel)]="selectedFacultyId"
              (ngModelChange)="loadDashboard()"
              [filter]="true"
              placeholder="Preview faculty member..."
              styleClass="w-60 text-sm"
            />
          }
          <p-button label="Refresh Portal" icon="pi pi-refresh" severity="secondary" [outlined]="true" size="small" (onClick)="loadDashboard()" />
        </div>
      </app-page-header>

      @if (canPreviewDirectory()) {
        <app-college-context-bar (collegeChanged)="onCollegeChanged()" />
      }

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadDashboard()" />
      } @else if (loading() && !dashboard()) {
        <app-skeleton-loader preset="card" [rows]="4" />
      } @else if (dashboard() && !dashboard()!.hasLinkedFacultyProfile) {
        <app-empty-state
          title="No Linked Faculty Profile"
          [description]="dashboard()!.emptyStateMessage || 'Contact HR to link your account to a faculty profile.'"
          icon="pi pi-briefcase"
        />
      } @else if (dashboard()?.overview; as ov) {
        <section class="surface-card p-6 bg-gradient-to-br from-[var(--surface-card)] to-[var(--surface-muted)]">
          <div class="flex flex-col lg:flex-row lg:items-center justify-between gap-6">
            <div class="space-y-1.5">
              <div class="flex flex-wrap items-center gap-2">
                <span class="px-2.5 py-0.5 rounded-md text-xs font-mono font-semibold bg-[var(--surface-active)] text-[var(--text-brand)]">{{ ov.employeeCode }}</span>
                <app-status-badge [label]="ov.status" [tone]="ov.status === 'Active' ? 'success' : 'warning'" />
                <span class="text-xs text-[var(--text-muted)]">{{ ov.collegeName }}</span>
              </div>
              <h2 class="text-2xl font-semibold tracking-tight m-0">Welcome, {{ ov.fullName }}</h2>
              <p class="text-sm text-[var(--text-secondary)] m-0">
                {{ ov.designation }} · {{ ov.employmentType }} @if (ov.primaryDepartmentName) { · {{ ov.primaryDepartmentName }} } @if (ov.officeLocation) { · {{ ov.officeLocation }} }
              </p>
            </div>

            <div class="w-full lg:w-72 surface-card p-4 space-y-2">
              <div class="flex items-center justify-between text-xs">
                <span class="font-medium text-[var(--text-secondary)]">Weekly Teaching Load</span>
                <span class="font-semibold">{{ ov.allocatedWeeklyHours }} / {{ ov.maxWeeklyHours }} hrs</span>
              </div>
              <p-progressbar [value]="workloadPct()" [showValue]="false" styleClass="h-2.5" />
              <div class="text-[11px] text-[var(--text-muted)]">{{ ov.assignedSubjectsCount }} subjects · {{ ov.assignedClassesCount }} class groups · {{ ov.totalAssignedStudentsCount }} students</div>
            </div>
          </div>
        </section>

        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Today's Classes"
            [value]="'' + ov.todaysClassesCount"
            [hint]="dashboard()!.weeklyTimetable.length + ' weekly timetable slots'"
            icon="pi pi-clock"
            badgeLabel="Schedule"
            badgeTone="info"
          />
          <app-metric-card
            label="Assigned Students"
            [value]="'' + ov.totalAssignedStudentsCount"
            [hint]="ov.assignedSubjectsCount + ' allocated courses'"
            icon="pi pi-users"
          />
          <app-metric-card
            label="Upcoming Exam Duties"
            [value]="'' + ov.upcomingExamDutiesCount"
            [hint]="ov.activeSubstitutionsCount + ' active substitutions'"
            icon="pi pi-id-card"
            [badgeLabel]="ov.upcomingExamDutiesCount > 0 ? 'Duty' : 'Clear'"
            [badgeTone]="ov.upcomingExamDutiesCount > 0 ? 'warning' : 'success'"
          />
          <app-metric-card
            label="Leaves & Notices"
            [value]="ov.pendingLeaveRequestsCount + ' Pending · ' + ov.unreadAnnouncementsCount + ' Alerts'"
            [hint]="dashboard()!.academicCalendar.length + ' academic calendar items'"
            icon="pi pi-bell"
          />
        </div>

        <section class="surface-card p-5">
          <p-tabs [(value)]="activeTab">
            <p-tablist>
              <p-tab value="schedule">Today & Weekly Timetable</p-tab>
              <p-tab value="rosters">Subjects, Student Lists & Marks</p-tab>
              <p-tab value="attendance">Attendance Entry</p-tab>
              <p-tab value="assignments">Assignments ({{ assignments().length }})</p-tab>
              <p-tab value="exams">Exam Duties ({{ dashboard()!.examResponsibilities.length }})</p-tab>
              <p-tab value="leaves">Leaves & Substitutions</p-tab>
              <p-tab value="calendar">Notices & Academic Calendar</p-tab>
            </p-tablist>

            <p-tabpanels>
              <!-- 1. Today & Weekly Timetable -->
              <p-tabpanel value="schedule">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Today's Classes</h3>
                    @if (dashboard()!.todaysClasses.length === 0) {
                      <app-empty-state title="No classes today" description="You have no scheduled sessions for today." icon="pi pi-sun" />
                    } @else {
                      @for (cls of dashboard()!.todaysClasses; track cls.id) {
                        <div class="surface-card p-3.5 border-l-4 border-l-indigo-500">
                          <div class="text-xs font-semibold text-[var(--text-brand)]">{{ cls.startTime }} - {{ cls.endTime }} · {{ cls.sessionType }}</div>
                          <div class="text-sm font-semibold mt-0.5">{{ cls.subjectName }}</div>
                          <div class="text-xs text-[var(--text-secondary)]">{{ cls.courseName }} @if (cls.sectionName) { · {{ cls.sectionName }} } · {{ cls.roomLabel || 'Room TBA' }}</div>
                        </div>
                      }
                    }
                  </div>

                  <div class="lg:col-span-2 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Weekly Teaching Timetable</h3>
                    @if (dashboard()!.weeklyTimetable.length === 0) {
                      <app-empty-state title="No weekly timetable slots" description="Timetable slots appear once assigned by your department." icon="pi pi-calendar" />
                    } @else {
                      <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        @for (slot of dashboard()!.weeklyTimetable; track slot.id) {
                          <div class="surface-card p-3.5 flex items-start justify-between gap-2">
                            <div>
                              <div class="text-xs font-semibold text-[var(--text-brand)]">{{ slot.dayOfWeek }} · {{ slot.startTime }} - {{ slot.endTime }}</div>
                              <div class="text-sm font-semibold">{{ slot.subjectName }}</div>
                              <div class="text-xs text-[var(--text-secondary)]">{{ slot.courseName }} @if (slot.sectionName) { · {{ slot.sectionName }} } · {{ slot.roomLabel || 'Room TBA' }}</div>
                            </div>
                            <app-status-badge [label]="slot.durationHours + 'h'" tone="neutral" [dot]="false" />
                          </div>
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 2. Assigned Subjects, Student Lists & Batch Marks Entry -->
              <p-tabpanel value="rosters">
                <div class="space-y-4 pt-4">
                  <div class="flex flex-wrap items-center justify-between gap-3">
                    <div class="flex flex-wrap items-center gap-2">
                      <label for="fp-subj" class="sr-only">Select assigned subject</label>
                      <p-select
                        inputId="fp-subj"
                        [options]="dashboard()!.assignedSubjects"
                        optionLabel="subjectName"
                        optionValue="id"
                        [(ngModel)]="selectedAllocationId"
                        (ngModelChange)="onAllocationSelected()"
                        placeholder="Select assigned subject..."
                        styleClass="w-72 text-sm"
                      />
                    </div>
                    @if (subjectStudents().length > 0) {
                      <p-button label="Save Batch Marks & Grades" icon="pi pi-save" size="small" [loading]="saving()" (onClick)="saveBatchMarks()" />
                    }
                  </div>

                  @if (subjectStudents().length === 0) {
                    <app-empty-state title="No enrolled students for subject" description="Select an allocated subject whose students are registered in SIS." icon="pi pi-users" />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm border-collapse">
                        <thead>
                          <tr class="text-left text-xs uppercase text-[var(--text-muted)] border-b border-[var(--border-subtle)]">
                            <th class="py-2 pr-3">Student ID</th>
                            <th class="py-2 pr-3">Student Name</th>
                            <th class="py-2 pr-3">Attendance %</th>
                            <th class="py-2 pr-3">Internal</th>
                            <th class="py-2 pr-3">External</th>
                            <th class="py-2 pr-3">Grade</th>
                            <th class="py-2 pr-3">Grade Pts</th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (st of subjectStudents(); track st.studentId) {
                            <tr class="border-b border-[var(--border-subtle)]">
                              <td class="py-2 pr-3 font-mono text-xs text-[var(--text-brand)]">{{ st.studentIdNumber }}</td>
                              <td class="py-2 pr-3">
                                <div class="font-medium">{{ st.fullName }}</div>
                                <div class="text-xs text-[var(--text-muted)]">{{ st.email }}</div>
                              </td>
                              <td class="py-2 pr-3 text-xs">{{ st.currentAttendancePercentage ?? 100 }}%</td>
                              <td class="py-2 pr-3"><input type="number" pInputText [(ngModel)]="st.internalMarks" class="w-20 text-xs" /></td>
                              <td class="py-2 pr-3"><input type="number" pInputText [(ngModel)]="st.externalMarks" class="w-20 text-xs" /></td>
                              <td class="py-2 pr-3"><input pInputText [(ngModel)]="st.letterGrade" class="w-16 text-xs" placeholder="A+" /></td>
                              <td class="py-2 pr-3"><input type="number" pInputText [(ngModel)]="st.gradePoints" class="w-20 text-xs" /></td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </div>
                  }
                </div>
              </p-tabpanel>

              <!-- 3. Class Attendance Entry -->
              <p-tabpanel value="attendance">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="lg:col-span-2 surface-card p-4 space-y-4">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <h3 class="text-sm font-semibold m-0">Record Class Attendance</h3>
                      <p-button label="Submit Attendance" icon="pi pi-check" size="small" [loading]="saving()" [disabled]="subjectStudents().length === 0 || !attendanceSessionForm.topicCovered" (onClick)="submitClassAttendance()" />
                    </div>
                    <div class="grid grid-cols-1 sm:grid-cols-4 gap-2">
                      <input type="date" pInputText [(ngModel)]="attendanceSessionForm.sessionDate" class="text-xs" />
                      <input type="time" pInputText [(ngModel)]="attendanceSessionForm.startTime" class="text-xs" />
                      <input type="time" pInputText [(ngModel)]="attendanceSessionForm.endTime" class="text-xs" />
                      <input pInputText [(ngModel)]="attendanceSessionForm.topicCovered" placeholder="Topic Covered *" class="text-xs" />
                    </div>
                    @for (st of subjectStudents(); track st.studentId) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between gap-2 text-xs">
                        <div>
                          <span class="font-mono text-[var(--text-brand)] mr-2">{{ st.studentIdNumber }}</span>
                          <span class="font-semibold">{{ st.fullName }}</span>
                        </div>
                        <p-select
                          [options]="['Present', 'Absent', 'Late', 'Excused']"
                          [(ngModel)]="attendanceMarks[st.studentId]"
                          styleClass="w-32 text-xs"
                        />
                      </div>
                    }
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Recent Sessions ({{ attendanceSessions().length }})</h3>
                    @for (ses of attendanceSessions(); track ses.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 text-xs space-y-1">
                        <div class="font-semibold">{{ ses.subjectName }} ({{ ses.sessionDate }})</div>
                        <div class="text-[var(--text-secondary)]">{{ ses.topicCovered }}</div>
                        <div class="text-[11px] text-emerald-600">P: {{ ses.presentCount }} · L: {{ ses.lateCount }} · A: {{ ses.absentCount }}</div>
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 4. Assignments Management -->
              <p-tabpanel value="assignments">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Publish Assignment to Class</h3>
                    <input pInputText [(ngModel)]="newAssignment.title" placeholder="Assignment Title *" class="w-full text-xs" />
                    <textarea pTextarea rows="3" [(ngModel)]="newAssignment.description" placeholder="Instructions *" class="w-full text-xs"></textarea>
                    <div class="grid grid-cols-2 gap-2">
                      <input type="date" pInputText [(ngModel)]="newAssignment.dueDate" class="text-xs" />
                      <input type="number" pInputText [(ngModel)]="newAssignment.maxScore" placeholder="Max Score" class="text-xs" />
                    </div>
                    <p-button label="Assign to Subject Students" icon="pi pi-send" size="small" [disabled]="!selectedAllocation() || !newAssignment.title || !newAssignment.description" (onClick)="publishAssignment()" />
                  </div>

                  <div class="lg:col-span-2 space-y-2.5">
                    @if (assignments().length === 0) {
                      <app-empty-state title="No class assignments" description="Publish coursework or lab exercises to registered students." icon="pi pi-book" />
                    } @else {
                      @for (asg of assignments(); track asg.assignmentId) {
                        <div class="surface-card p-3.5 flex items-center justify-between gap-3 text-xs">
                          <div>
                            <div class="font-semibold text-sm">{{ asg.title }} — {{ asg.studentName }} ({{ asg.studentIdNumber }})</div>
                            <div class="text-[var(--text-secondary)]">{{ asg.subjectName }} · Due {{ asg.dueAtUtc | date: 'mediumDate' }} @if (asg.submissionNotes) { · Submission: {{ asg.submissionNotes }} }</div>
                          </div>
                          <div class="flex items-center gap-2 shrink-0">
                            <app-status-badge [label]="asg.status" [tone]="asg.status === 'Graded' ? 'success' : asg.status === 'Submitted' ? 'info' : 'warning'" />
                            <p-button label="Grade" icon="pi pi-check" [outlined]="true" size="small" (onClick)="openGradeModal(asg)" />
                          </div>
                        </div>
                      }
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 5. Exam Responsibilities -->
              <p-tabpanel value="exams">
                <div class="space-y-3 pt-4">
                  @if (dashboard()!.examResponsibilities.length === 0) {
                    <app-empty-state title="No exam duties assigned" description="Invigilation and evaluation assignments will appear here." icon="pi pi-id-card" />
                  } @else {
                    @for (ex of dashboard()!.examResponsibilities; track ex.id) {
                      <div class="surface-card p-4 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold text-sm">{{ ex.examName }} · {{ ex.subjectName }}</div>
                          <div class="text-[var(--text-secondary)]">{{ ex.dutyRole }} · {{ ex.examDate }} {{ ex.startTime }}-{{ ex.endTime }} · {{ ex.hallOrRoom || 'Room TBA' }}</div>
                        </div>
                        <app-status-badge [label]="ex.isCompleted ? 'Completed' : 'Assigned'" [tone]="ex.isCompleted ? 'success' : 'info'" />
                      </div>
                    }
                  }
                </div>
              </p-tabpanel>

              <!-- 6. Leave Requests & Substitutions -->
              <p-tabpanel value="leaves">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">My Leave Requests</h3>
                      @if (!canPreviewDirectory()) {
                        <p-button label="Request Leave" icon="pi pi-plus" size="small" (onClick)="leaveModalOpen = true" />
                      }
                    </div>
                    @for (lv of dashboard()!.leaveRequests; track lv.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ lv.requestNumber }} · {{ lv.leaveType }} ({{ lv.startDate }} - {{ lv.endDate }})</div>
                          <div class="text-[var(--text-secondary)]">{{ lv.reason }}</div>
                        </div>
                        <div class="flex items-center gap-2">
                          <app-status-badge [label]="lv.status" [tone]="leaveTone(lv.status)" />
                          @if (!canPreviewDirectory() && lv.status === 'Pending') {
                            <p-button label="Cancel" [text]="true" size="small" (onClick)="cancelLeave(lv.id)" />
                          }
                        </div>
                      </div>
                    }
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Substitutions & Cover Duties</h3>
                    @for (sub of dashboard()!.substitutions; track sub.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ sub.subjectName }} ({{ sub.substitutionDate }} · {{ sub.startTime }}-{{ sub.endTime }})</div>
                          <div class="text-[var(--text-secondary)]">{{ sub.originalFacultyName }} -> {{ sub.substituteFacultyName }}</div>
                        </div>
                        <div class="flex items-center gap-1">
                          <app-status-badge [label]="sub.status" [tone]="sub.status === 'Accepted' ? 'success' : 'warning'" />
                          @if (!canPreviewDirectory() && sub.status === 'Assigned' && sub.substituteFacultyId === ov.facultyMemberId) {
                            <p-button label="Accept" [text]="true" size="small" (onClick)="respondSub(sub.id, 'Accepted')" />
                          }
                        </div>
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 7. Notifications & Academic Calendar -->
              <p-tabpanel value="calendar">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Faculty Notifications & Notices</h3>
                    @for (n of dashboard()!.notifications; track n.id) {
                      <div class="surface-card p-3.5 space-y-1 text-xs">
                        <div class="flex items-center justify-between">
                          <span class="font-semibold text-sm">{{ n.title }}</span>
                          <app-status-badge [label]="n.category" tone="info" [dot]="false" />
                        </div>
                        <p class="text-[var(--text-secondary)] m-0">{{ n.messageBody }}</p>
                      </div>
                    }
                  </div>

                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Academic Calendar & Holidays</h3>
                    @for (cal of dashboard()!.academicCalendar; track cal.id) {
                      <div class="surface-card p-3.5 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold text-sm">{{ cal.title }}</div>
                          <div class="text-[var(--text-secondary)]">{{ cal.startDate }} @if (cal.endDate && cal.endDate !== cal.startDate) { to {{ cal.endDate }} } · {{ cal.description || cal.category }}</div>
                        </div>
                        <app-status-badge [label]="cal.isHoliday ? 'Holiday' : cal.category" [tone]="cal.isHoliday ? 'warning' : 'info'" [dot]="false" />
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        </section>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="leaveModalOpen" header="Submit Leave Request" [modal]="true" [style]="{ width: '30rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="leaveTypes" [(ngModel)]="leaveForm.leaveType" styleClass="w-full" />
          <div class="grid grid-cols-2 gap-2">
            <input type="date" pInputText [(ngModel)]="leaveForm.startDate" class="w-full" />
            <input type="date" pInputText [(ngModel)]="leaveForm.endDate" class="w-full" />
          </div>
          <textarea pTextarea rows="3" [(ngModel)]="leaveForm.reason" placeholder="Reason *" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="leaveModalOpen = false" />
            <p-button label="Submit Leave" icon="pi pi-send" (onClick)="submitLeave()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="gradeModalOpen" header="Grade Student Assignment" [modal]="true" [style]="{ width: '26rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <input type="number" pInputText [(ngModel)]="gradeForm.score" placeholder="Score *" class="w-full" />
          <textarea pTextarea rows="3" [(ngModel)]="gradeForm.feedback" placeholder="Feedback" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="gradeModalOpen = false" />
            <p-button label="Save Grade" icon="pi pi-check" (onClick)="saveGrade()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class FacultyPortalPage implements OnInit {
  private readonly facultyApi = inject(FacultyApiService);
  private readonly auth = inject(AuthService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected activeTab = 'schedule';
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly dashboard = signal<FacultyPortalDashboard | null>(null);
  protected readonly directoryFaculty = signal<FacultyListItem[]>([]);
  protected readonly subjectStudents = signal<FacultyStudentListItem[]>([]);
  protected readonly attendanceSessions = signal<ClassAttendanceSession[]>([]);
  protected readonly assignments = signal<FacultyStudentAssignment[]>([]);

  protected selectedFacultyId: string | null = null;
  protected selectedAllocationId: string | null = null;
  protected attendanceMarks: Record<string, StudentSessionAttendanceStatus> = {};

  protected attendanceSessionForm = {
    sessionDate: new Date().toISOString().slice(0, 10),
    startTime: '09:00',
    endTime: '10:00',
    topicCovered: ''
  };

  protected newAssignment = {
    title: '',
    description: '',
    dueDate: new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 10),
    maxScore: 100
  };

  protected leaveModalOpen = false;
  protected readonly leaveTypes: FacultyLeaveType[] = ['Casual', 'Sick', 'Earned', 'AcademicDuty', 'Conference', 'Sabbatical'];
  protected leaveForm: { leaveType: FacultyLeaveType; startDate: string; endDate: string; reason: string } = {
    leaveType: 'Casual',
    startDate: new Date().toISOString().slice(0, 10),
    endDate: new Date().toISOString().slice(0, 10),
    reason: ''
  };

  protected gradeModalOpen = false;
  private gradingAssignmentId = '';
  protected gradeForm = { score: 90, feedback: '' };

  protected readonly canPreviewDirectory = computed(() =>
    this.auth.hasPermission('faculty.read')
  );

  protected readonly workloadPct = computed(() => {
    const ov = this.dashboard()?.overview;
    if (!ov || ov.maxWeeklyHours <= 0) return 0;
    return Math.min(100, Math.round((ov.allocatedWeeklyHours / ov.maxWeeklyHours) * 100));
  });

  protected readonly selectedAllocation = computed<FacultySubjectAllocation | null>(() => {
    const allocs = this.dashboard()?.assignedSubjects ?? [];
    return allocs.find((a) => a.id === this.selectedAllocationId) ?? allocs[0] ?? null;
  });

  async ngOnInit(): Promise<void> {
    if (this.canPreviewDirectory()) {
      await this.context.ensureInitialized();
      await this.loadDirectoryList();
    }
    await this.loadDashboard();
  }

  async onCollegeChanged(): Promise<void> {
    this.selectedFacultyId = null;
    await this.loadDirectoryList();
    await this.loadDashboard();
  }

  async loadDirectoryList(): Promise<void> {
    try {
      const res = await firstValueFrom(
        this.facultyApi.getFaculty({ collegeId: this.context.selectedCollegeId(), pageSize: 50 })
      );
      this.directoryFaculty.set(res.items);
      if (!this.selectedFacultyId && res.items.length > 0) {
        this.selectedFacultyId = res.items[0].id;
      }
    } catch {
      this.directoryFaculty.set([]);
    }
  }

  async loadDashboard(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.canPreviewDirectory() ? this.context.selectedCollegeId() : null;

    try {
      const [dash, sessions, asgs] = await Promise.all([
        firstValueFrom(this.facultyApi.getPortalDashboard(this.selectedFacultyId, collegeId)),
        firstValueFrom(this.facultyApi.getAttendanceSessions(this.selectedFacultyId, collegeId)),
        firstValueFrom(this.facultyApi.getClassAssignments(null, this.selectedFacultyId, collegeId))
      ]);
      this.dashboard.set(dash);
      this.attendanceSessions.set(sessions);
      this.assignments.set(asgs);

      if (dash.assignedSubjects.length > 0) {
        this.selectedAllocationId = this.selectedAllocationId ?? dash.assignedSubjects[0].id;
        await this.onAllocationSelected();
      } else {
        this.subjectStudents.set([]);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async onAllocationSelected(): Promise<void> {
    const alloc = this.selectedAllocation();
    if (!alloc) {
      this.subjectStudents.set([]);
      return;
    }

    const collegeId = this.canPreviewDirectory() ? this.context.selectedCollegeId() : null;
    const students = await firstValueFrom(
      this.facultyApi.getSubjectStudents(
        alloc.subjectId,
        alloc.semesterId,
        alloc.sectionId,
        this.selectedFacultyId,
        collegeId
      )
    );
    this.subjectStudents.set(students);
    const marks: Record<string, StudentSessionAttendanceStatus> = {};
    for (const st of students) {
      marks[st.studentId] = 'Present';
    }
    this.attendanceMarks = marks;
  }

  async submitClassAttendance(): Promise<void> {
    const alloc = this.selectedAllocation();
    if (!alloc || !alloc.semesterId) return;
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.facultyApi.submitClassAttendance(
          {
            collegeId: this.canPreviewDirectory() ? this.context.selectedCollegeId() : null,
            academicYearId: alloc.academicYearId,
            semesterId: alloc.semesterId,
            subjectId: alloc.subjectId,
            sectionId: alloc.sectionId,
            sessionDate: this.attendanceSessionForm.sessionDate,
            startTime: `${this.attendanceSessionForm.startTime}:00`,
            endTime: `${this.attendanceSessionForm.endTime}:00`,
            topicCovered: this.attendanceSessionForm.topicCovered,
            entries: this.subjectStudents().map((s) => ({
              studentId: s.studentId,
              status: this.attendanceMarks[s.studentId] ?? 'Present'
            }))
          },
          this.selectedFacultyId
        )
      );
      this.attendanceSessionForm.topicCovered = '';
      this.toast.success('Attendance recorded', 'Student attendance percentages updated in SIS.');
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Submission failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async saveBatchMarks(): Promise<void> {
    const items = this.subjectStudents()
      .filter((s) => !!s.courseRegistrationId)
      .map((s) => ({
        courseRegistrationId: s.courseRegistrationId!,
        status: 'Completed',
        internalMarks: s.internalMarks,
        externalMarks: s.externalMarks,
        letterGrade: s.letterGrade,
        gradePoints: s.gradePoints
      }));
    if (items.length === 0) return;

    this.saving.set(true);
    try {
      await firstValueFrom(
        this.facultyApi.batchEnterMarks(
          { collegeId: this.canPreviewDirectory() ? this.context.selectedCollegeId() : null, items },
          this.selectedFacultyId
        )
      );
      this.toast.success('Marks saved', 'Student GPAs & course results updated.');
      await this.onAllocationSelected();
    } catch (err) {
      this.toast.error('Marks save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async publishAssignment(): Promise<void> {
    const alloc = this.selectedAllocation();
    if (!alloc || !alloc.semesterId) return;
    await firstValueFrom(
      this.facultyApi.createClassAssignment(
        {
          collegeId: this.canPreviewDirectory() ? this.context.selectedCollegeId() : null,
          semesterId: alloc.semesterId,
          subjectId: alloc.subjectId,
          sectionId: alloc.sectionId,
          subjectName: alloc.subjectName,
          title: this.newAssignment.title,
          description: this.newAssignment.description,
          dueAtUtc: `${this.newAssignment.dueDate}T23:59:00Z`,
          maxScore: Number(this.newAssignment.maxScore)
        },
        this.selectedFacultyId
      )
    );
    this.newAssignment.title = '';
    this.newAssignment.description = '';
    this.toast.success('Assignment published', 'Delivered to enrolled student portals.');
    await this.loadDashboard();
  }

  openGradeModal(asg: FacultyStudentAssignment): void {
    this.gradingAssignmentId = asg.assignmentId;
    this.gradeForm = { score: asg.score ?? asg.maxScore, feedback: asg.feedback ?? '' };
    this.gradeModalOpen = true;
  }

  async saveGrade(): Promise<void> {
    await firstValueFrom(
      this.facultyApi.gradeAssignment(this.gradingAssignmentId, {
        collegeId: this.canPreviewDirectory() ? this.context.selectedCollegeId() : null,
        score: Number(this.gradeForm.score),
        feedback: this.gradeForm.feedback || null
      })
    );
    this.gradeModalOpen = false;
    this.toast.success('Assignment graded', 'Score recorded.');
    await this.loadDashboard();
  }

  async submitLeave(): Promise<void> {
    await firstValueFrom(this.facultyApi.submitSelfLeaveRequest(this.leaveForm));
    this.leaveModalOpen = false;
    this.leaveForm.reason = '';
    this.toast.success('Leave requested', 'Submitted for approval.');
    await this.loadDashboard();
  }

  async cancelLeave(id: string): Promise<void> {
    await firstValueFrom(this.facultyApi.cancelSelfLeaveRequest(id));
    await this.loadDashboard();
  }

  async respondSub(id: string, status: 'Accepted' | 'Declined'): Promise<void> {
    await firstValueFrom(this.facultyApi.respondSelfSubstitution(id, { status }));
    await this.loadDashboard();
  }

  leaveTone(status: string): BadgeTone {
    switch (status) {
      case 'Approved': return 'success';
      case 'Pending': return 'warning';
      case 'Rejected': return 'danger';
      default: return 'neutral';
    }
  }
}
