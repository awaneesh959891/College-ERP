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
import { SAAS_FEATURES, SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { StudentsApiService } from '@core/students/students-api.service';
import {
  StudentAssignment,
  StudentCertificate,
  StudentCommunication,
  StudentDocument,
  StudentListItem,
  StudentPortalDashboard,
  StudentRequestCategory,
  StudentRequestItem,
  StudentRequestPriority
} from '@core/students/students.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-student-portal-page',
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
    BarChartComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [
    `
      .ring-progress {
        transition: stroke-dashoffset 600ms var(--ease-standard);
      }

      @media (prefers-reduced-motion: reduce) {
        .ring-progress {
          transition: none;
        }
      }
    `
  ],
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Personalized Student Experience"
        title="Student Portal Dashboard"
        subtitle="Academic progress, attendance, class timetable, exams, results, assignments, fees, library, hostel, transport, certificates, and support."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canPreviewDirectory() && directoryStudents().length > 0) {
            <label for="portal-student-picker" class="sr-only">Preview student portal</label>
            <p-select
              inputId="portal-student-picker"
              [options]="directoryStudents()"
              optionLabel="fullName"
              optionValue="id"
              [(ngModel)]="selectedStudentId"
              (ngModelChange)="loadDashboard()"
              [filter]="true"
              placeholder="Preview student..."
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
      } @else if (dashboard() && !dashboard()!.hasLinkedStudentProfile) {
        <app-empty-state
          title="No Linked Student Profile"
          [description]="dashboard()!.emptyStateMessage || 'Ask your college administrator to link your user account to a student record.'"
          icon="pi pi-user-plus"
        />
      } @else if (dashboard()?.overview; as ov) {
        <!-- Hero Academic Overview & Attendance Ring -->
        <section class="surface-card p-6 bg-gradient-to-br from-[var(--surface-card)] to-[var(--surface-muted)]">
          <div class="flex flex-col lg:flex-row lg:items-center justify-between gap-6">
            <div class="space-y-2 min-w-0">
              <div class="flex flex-wrap items-center gap-2">
                <span class="px-2.5 py-0.5 rounded-md text-xs font-mono font-semibold bg-[var(--surface-active)] text-[var(--text-brand)]">
                  {{ ov.studentIdNumber }}
                </span>
                <app-status-badge [label]="ov.status" [tone]="ov.status === 'Active' ? 'success' : 'warning'" />
                <span class="text-xs text-[var(--text-muted)]">{{ ov.collegeName }}</span>
              </div>
              <h2 class="text-2xl font-semibold tracking-tight m-0 text-[var(--text-primary)]">
                Welcome back, {{ ov.fullName }}
              </h2>
              <p class="text-sm text-[var(--text-secondary)] m-0">
                {{ ov.courseName }}
                @if (ov.branchName) { · {{ ov.branchName }} }
                · Year {{ ov.currentYearOfStudy }} ({{ ov.batchLabel }})
                @if (ov.semesterName) { · {{ ov.semesterName }} }
                @if (ov.sectionName) { · Section {{ ov.sectionName }} }
              </p>
              <div class="flex flex-wrap items-center gap-4 pt-1 text-xs text-[var(--text-muted)]">
                <span><i class="pi pi-envelope mr-1"></i>{{ ov.email }}</span>
                <span><i class="pi pi-phone mr-1"></i>{{ ov.phoneNumber }}</span>
                <span><i class="pi pi-star mr-1 text-amber-500"></i>CGPA {{ ov.cumulativeGpa | number: '1.2-2' }} · {{ ov.totalCreditsEarned }} Credits</span>
              </div>
            </div>

            <!-- Interactive Attendance Ring Widget -->
            <div class="flex items-center gap-5 shrink-0 bg-[var(--surface-card)] rounded-2xl p-4 border border-[var(--border-subtle)] shadow-xs">
              <div class="relative w-24 h-24 shrink-0">
                <svg viewBox="0 0 100 100" class="w-full h-full -rotate-90" role="img" aria-label="Attendance percentage">
                  <circle cx="50" cy="50" r="40" fill="none" stroke="var(--border-subtle)" stroke-width="10" />
                  <circle
                    cx="50"
                    cy="50"
                    r="40"
                    fill="none"
                    [attr.stroke]="ov.attendancePercentage >= 75 ? '#10b981' : '#f59e0b'"
                    stroke-width="10"
                    stroke-linecap="round"
                    stroke-dasharray="251.33"
                    [attr.stroke-dashoffset]="attendanceDashOffset()"
                    class="ring-progress"
                  />
                </svg>
                <div class="absolute inset-0 flex flex-col items-center justify-center text-center">
                  <span class="text-lg font-semibold text-[var(--text-primary)]">{{ ov.attendancePercentage | number: '1.0-1' }}%</span>
                  <span class="text-[10px] uppercase tracking-wider text-[var(--text-muted)]">Attend</span>
                </div>
              </div>
              <div class="space-y-1 text-xs">
                <div class="font-semibold text-[var(--text-primary)]">Attendance Standing</div>
                <p class="text-[var(--text-secondary)] m-0">
                  {{ ov.attendancePercentage >= 75 ? 'Eligible for upcoming exams (≥ 75%)' : 'Below 75% threshold — attend upcoming sessions' }}
                </p>
                <div class="text-[11px] text-[var(--text-muted)]">{{ ov.activeCoursesCount }} active courses · {{ ov.academicYearName }}</div>
              </div>
            </div>
          </div>
        </section>

        <!-- Portal KPI Row -->
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Cumulative GPA"
            [value]="(ov.cumulativeGpa | number: '1.2-2') ?? '0.00'"
            [hint]="ov.totalCreditsEarned + ' total credits earned'"
            icon="pi pi-chart-line"
            badgeLabel="Academics"
            badgeTone="info"
          />
          <app-metric-card
            label="Pending Assignments"
            [value]="'' + ov.pendingAssignmentsCount"
            [hint]="ov.upcomingExamsCount + ' upcoming exams scheduled'"
            icon="pi pi-file-check"
            [badgeLabel]="ov.pendingAssignmentsCount > 0 ? 'Action' : 'Clear'"
            [badgeTone]="ov.pendingAssignmentsCount > 0 ? 'warning' : 'success'"
          />
          <app-metric-card
            label="Fee Balance Due"
            [value]="ov.feeCurrencyCode + ' ' + ((ov.pendingFeeBalance | number: '1.0-2') ?? '0')"
            [hint]="ov.pendingFeeBalance > 0 ? 'Pending institutional dues' : 'All dues cleared'"
            icon="pi pi-wallet"
            [badgeLabel]="ov.pendingFeeBalance > 0 ? 'Due' : 'Paid'"
            [badgeTone]="ov.pendingFeeBalance > 0 ? 'danger' : 'success'"
          />
          <app-metric-card
            label="Library / Alerts"
            [value]="ov.activeLibraryBooksCount + ' Books · ' + ov.unreadNotificationsCount + ' Alerts'"
            [hint]="ov.openRequestsCount + ' open support requests'"
            icon="pi pi-bell"
          />
        </div>

        <!-- Portal Workspace Tabs -->
        <section class="surface-card p-5">
          <p-tabs [(value)]="activeTab">
            <p-tablist>
              <p-tab value="overview">Today & Timetable</p-tab>
              <p-tab value="academics">Exams, Results & Assignments</p-tab>
              <p-tab value="fees">Fees & Payments</p-tab>
              @if (entitlements.hasAnyFeature([features.LIBRARY_MANAGEMENT, features.HOSTEL_MANAGEMENT, features.TRANSPORT_MANAGEMENT])) {
                <p-tab value="campus">Library, Hostel & Transport</p-tab>
              }
              <p-tab value="docs">Documents & Certificates</p-tab>
              <p-tab value="inbox">Alerts, Notices & Support</p-tab>
              <p-tab value="settings">Profile Settings</p-tab>
            </p-tablist>

            <p-tabpanels>
              <!-- 1. Today & Timetable -->
              <p-tabpanel value="overview">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="space-y-4">
                    <h3 class="text-sm font-semibold m-0">Upcoming Classes</h3>
                    @if (dashboard()!.upcomingClasses.length === 0) {
                      <app-empty-state title="No upcoming classes" description="Class schedule will appear once your department publishes the timetable." icon="pi pi-clock" />
                    } @else {
                      <div class="space-y-2.5">
                        @for (cls of dashboard()!.upcomingClasses; track cls.id) {
                          <div class="surface-card p-3.5 border-l-4 border-l-indigo-500">
                            <div class="flex items-center justify-between text-xs text-[var(--text-muted)]">
                              <span>{{ cls.dayOfWeek }} · {{ cls.startTime }} - {{ cls.endTime }}</span>
                              <app-status-badge [label]="cls.sessionType" tone="info" [dot]="false" />
                            </div>
                            <div class="font-semibold text-sm text-[var(--text-primary)] mt-1">{{ cls.subjectName }}</div>
                            <div class="text-xs text-[var(--text-secondary)] mt-0.5">{{ cls.facultyName }} · {{ cls.roomLabel || 'TBA' }}</div>
                          </div>
                        }
                      </div>
                    }

                    <h3 class="text-sm font-semibold m-0 pt-2">Subject Attendance Snapshot</h3>
                    <app-bar-chart [data]="courseAttendanceBars()" ariaLabel="Course attendance breakdown" />
                  </div>

                  <div class="lg:col-span-2 space-y-4">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Full Weekly Timetable</h3>
                    </div>
                    @if (dashboard()!.timetable.length === 0) {
                      <app-empty-state title="No timetable entries" description="No timetable slots published for your course yet." icon="pi pi-calendar" />
                    } @else {
                      <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        @for (slot of dashboard()!.timetable; track slot.id) {
                          <div class="surface-card p-3.5 flex items-start justify-between gap-2">
                            <div>
                              <div class="text-xs font-semibold text-[var(--text-brand)]">{{ slot.dayOfWeek }} · {{ slot.startTime }} - {{ slot.endTime }}</div>
                              <div class="text-sm font-semibold text-[var(--text-primary)]">{{ slot.subjectName }}</div>
                              <div class="text-xs text-[var(--text-secondary)]">{{ slot.facultyName }} · {{ slot.roomLabel || 'Room TBA' }}</div>
                            </div>
                            <app-status-badge [label]="slot.sessionType" tone="neutral" [dot]="false" />
                          </div>
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 2. Exams, Results & Assignments -->
              <p-tabpanel value="academics">
                <div class="space-y-6 pt-4">
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
                    <div class="space-y-3">
                      <h3 class="text-sm font-semibold m-0">Exam Schedule</h3>
                      @if (dashboard()!.examSchedules.length === 0) {
                        <app-empty-state title="No exams scheduled" description="Upcoming mid-term and semester exams will appear here." icon="pi pi-calendar-clock" />
                      } @else {
                        <div class="space-y-2.5">
                          @for (ex of dashboard()!.examSchedules; track ex.id) {
                            <div class="surface-card p-3.5 flex items-center justify-between gap-3">
                              <div>
                                <div class="text-xs font-semibold text-[var(--text-brand)]">{{ ex.examDate }} · {{ ex.startTime }} - {{ ex.endTime }}</div>
                                <div class="text-sm font-semibold">{{ ex.subjectName }} ({{ ex.examName }})</div>
                                <div class="text-xs text-[var(--text-secondary)]">{{ ex.examType }} · Hall: {{ ex.hallOrRoom || 'TBA' }} {{ ex.seatNumber ? '· Seat ' + ex.seatNumber : '' }}</div>
                              </div>
                              <span class="font-mono text-xs px-2 py-1 rounded bg-[var(--surface-muted)]">{{ ex.maxMarks }} Marks</span>
                            </div>
                          }
                        </div>
                      }
                    </div>

                    <div class="space-y-3">
                      <h3 class="text-sm font-semibold m-0">Assignments & Submissions</h3>
                      @if (dashboard()!.assignments.length === 0) {
                        <app-empty-state title="No assignments posted" description="Faculty coursework and lab assignments will appear here." icon="pi pi-book" />
                      } @else {
                        <div class="space-y-2.5">
                          @for (asg of dashboard()!.assignments; track asg.id) {
                            <div class="surface-card p-3.5 space-y-2">
                              <div class="flex items-start justify-between gap-2">
                                <div>
                                  <div class="text-xs text-[var(--text-muted)]">{{ asg.subjectName }} · Due {{ asg.dueAtUtc | date: 'mediumDate' }}</div>
                                  <div class="text-sm font-semibold">{{ asg.title }}</div>
                                </div>
                                <app-status-badge [label]="asg.status" [tone]="assignmentTone(asg.status)" />
                              </div>
                              <p class="text-xs text-[var(--text-secondary)] m-0">{{ asg.description }}</p>
                              <div class="flex items-center justify-between pt-1">
                                <span class="text-xs text-[var(--text-muted)]">
                                  @if (asg.score !== null && asg.score !== undefined) {
                                    Score: <strong class="text-[var(--text-primary)]">{{ asg.score }} / {{ asg.maxScore }}</strong>
                                  } @else {
                                    Max Score: {{ asg.maxScore }}
                                  }
                                </span>
                                @if (!canPreviewDirectory() && asg.status !== 'Graded') {
                                  <p-button [label]="asg.status === 'Assigned' ? 'Submit Work' : 'Update Submission'" icon="pi pi-upload" size="small" [outlined]="true" (onClick)="openSubmitAssignment(asg)" />
                                }
                              </div>
                            </div>
                          }
                        </div>
                      }
                    </div>
                  </div>

                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Registered Courses & Academic Results</h3>
                    @if (dashboard()!.courseResults.length === 0) {
                      <app-empty-state title="No course results yet" description="Enrolled subjects, internal/external marks, and grades appear here." icon="pi pi-list-check" />
                    } @else {
                      <div class="overflow-x-auto">
                        <table class="w-full text-sm border-collapse">
                          <thead>
                            <tr class="text-left text-xs uppercase text-[var(--text-muted)] border-b border-[var(--border-subtle)]">
                              <th class="py-2 pr-3">Code</th>
                              <th class="py-2 pr-3">Subject</th>
                              <th class="py-2 pr-3">Semester</th>
                              <th class="py-2 pr-3">Credits</th>
                              <th class="py-2 pr-3">Attendance</th>
                              <th class="py-2 pr-3">Marks</th>
                              <th class="py-2 pr-3">Grade / Points</th>
                            </tr>
                          </thead>
                          <tbody>
                            @for (cr of dashboard()!.courseResults; track cr.id) {
                              <tr class="border-b border-[var(--border-subtle)]">
                                <td class="py-2.5 pr-3 font-mono text-xs">{{ cr.subjectCode }}</td>
                                <td class="py-2.5 pr-3 font-medium">{{ cr.subjectName }}</td>
                                <td class="py-2.5 pr-3 text-xs text-[var(--text-secondary)]">{{ cr.semesterName }}</td>
                                <td class="py-2.5 pr-3 text-xs">{{ cr.credits }}</td>
                                <td class="py-2.5 pr-3 text-xs">{{ cr.attendancePercentage !== null && cr.attendancePercentage !== undefined ? cr.attendancePercentage + '%' : '—' }}</td>
                                <td class="py-2.5 pr-3 text-xs">{{ cr.totalMarks ?? '—' }}</td>
                                <td class="py-2.5 pr-3 font-semibold">{{ cr.letterGrade || '—' }} @if (cr.gradePoints !== null && cr.gradePoints !== undefined) { ({{ cr.gradePoints }}) }</td>
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 3. Fees & Payment History -->
              <p-tabpanel value="fees">
                @if (dashboard()!.fees; as fees) {
                  <div class="space-y-6 pt-4">
                    <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
                      <div class="surface-card p-4">
                        <div class="text-xs text-[var(--text-muted)]">Total Billed</div>
                        <div class="text-xl font-semibold mt-1">{{ fees.currencyCode }} {{ fees.totalBilled | number: '1.2-2' }}</div>
                      </div>
                      <div class="surface-card p-4">
                        <div class="text-xs text-[var(--text-muted)]">Total Paid</div>
                        <div class="text-xl font-semibold text-emerald-600 mt-1">{{ fees.currencyCode }} {{ fees.totalPaid | number: '1.2-2' }}</div>
                      </div>
                      <div class="surface-card p-4">
                        <div class="text-xs text-[var(--text-muted)]">Balance Due</div>
                        <div class="text-xl font-semibold text-amber-600 mt-1">{{ fees.currencyCode }} {{ fees.totalDue | number: '1.2-2' }}</div>
                      </div>
                    </div>

                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
                      <div class="space-y-3">
                        <h3 class="text-sm font-semibold m-0">Fee Dues Ledger</h3>
                        @if (fees.feeItems.length === 0) {
                          <app-empty-state title="No fee invoices" description="Tuition, hostel, and exam fee items appear here." icon="pi pi-receipt" />
                        } @else {
                          @for (fi of fees.feeItems; track fi.id) {
                            <div class="surface-card p-4 flex items-center justify-between gap-3">
                              <div>
                                <div class="text-xs font-mono text-[var(--text-brand)]">{{ fi.feeCode }} · {{ fi.category }}</div>
                                <div class="text-sm font-semibold">{{ fi.title }}</div>
                                <div class="text-xs text-[var(--text-secondary)]">Due {{ fi.dueDate }} · Balance: {{ fi.currencyCode }} {{ fi.balanceAmount | number: '1.2-2' }}</div>
                              </div>
                              <app-status-badge [label]="fi.status" [tone]="fi.status === 'Paid' ? 'success' : fi.status === 'Overdue' ? 'danger' : 'warning'" />
                            </div>
                          }
                        }
                      </div>

                      <div class="space-y-3">
                        <h3 class="text-sm font-semibold m-0">Payment History</h3>
                        @if (fees.payments.length === 0) {
                          <app-empty-state title="No payments recorded" description="Receipts appear once tuition or fee payments are posted." icon="pi pi-wallet" />
                        } @else {
                          @for (pay of fees.payments; track pay.id) {
                            <div class="surface-card p-4 flex items-center justify-between gap-3">
                              <div>
                                <div class="text-xs font-mono text-[var(--text-brand)]">{{ pay.receiptNumber }}</div>
                                <div class="text-sm font-semibold">{{ pay.feeTitle }}</div>
                                <div class="text-xs text-[var(--text-secondary)]">{{ pay.paymentMethod }} · Ref: {{ pay.transactionReference }} · {{ pay.paidAtUtc | date: 'mediumDate' }}</div>
                              </div>
                              <div class="flex items-center gap-2 shrink-0">
                                <span class="font-semibold text-sm text-emerald-600">+{{ pay.currencyCode }} {{ pay.amount | number: '1.2-2' }}</span>
                                <p-button
                                  label="Receipt"
                                  icon="pi pi-print"
                                  size="small"
                                  severity="secondary"
                                  [outlined]="true"
                                  (onClick)="officialDocs.openPortalFeeReceipt({
                                    receiptNumber: pay.receiptNumber,
                                    referenceNumber: pay.transactionReference,
                                    studentName: ov.fullName,
                                    studentIdNumber: ov.studentIdNumber,
                                    courseName: ov.courseName,
                                    feeTitle: pay.feeTitle,
                                    channelOrMethod: pay.paymentMethod,
                                    amount: pay.amount,
                                    currencyCode: pay.currencyCode,
                                    paidAtUtc: pay.paidAtUtc,
                                    status: 'Paid'
                                  }, { collegeName: ov.collegeName })"
                                />
                              </div>
                            </div>
                          }
                        }
                      </div>
                    </div>
                  </div>
                }
              </p-tabpanel>

              <!-- 4. Library, Hostel & Transport -->
              @if (entitlements.hasAnyFeature([features.LIBRARY_MANAGEMENT, features.HOSTEL_MANAGEMENT, features.TRANSPORT_MANAGEMENT])) {
              <p-tabpanel value="campus">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  @if (entitlements.hasFeature(features.HOSTEL_MANAGEMENT)) {
                  <div class="surface-card p-5 space-y-3">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0"><i class="pi pi-building mr-2 text-[var(--text-brand)]"></i>Hostel Details</h3>
                      <app-status-badge [label]="dashboard()!.hostel?.isHostelResident ? 'Resident' : 'Day Scholar'" [tone]="dashboard()!.hostel?.isHostelResident ? 'success' : 'neutral'" />
                    </div>
                    @if (dashboard()!.hostel; as h) {
                      @if (h.isHostelResident) {
                        <div class="space-y-1.5 text-xs">
                          <div><span class="text-[var(--text-muted)]">Block:</span> <strong>{{ h.blockName || '—' }}</strong></div>
                          <div><span class="text-[var(--text-muted)]">Room / Bed:</span> <strong>{{ h.roomNumber || '—' }} {{ h.bedNumber ? '/ Bed ' + h.bedNumber : '' }}</strong></div>
                          <div><span class="text-[var(--text-muted)]">Warden:</span> <strong>{{ h.wardenName || '—' }}</strong> {{ h.wardenPhone ? '(' + h.wardenPhone + ')' : '' }}</div>
                          <div><span class="text-[var(--text-muted)]">Hostel Fee Status:</span> <strong>{{ h.feeStatus || 'Active' }}</strong></div>
                        </div>
                      } @else {
                        <p class="text-xs text-[var(--text-secondary)] m-0">Not enrolled in on-campus hostel accommodation.</p>
                      }
                    } @else {
                      <p class="text-xs text-[var(--text-secondary)] m-0">Not enrolled in on-campus hostel accommodation.</p>
                    }
                  </div>
                  }

                  @if (entitlements.hasFeature(features.TRANSPORT_MANAGEMENT)) {
                  <div class="surface-card p-5 space-y-3">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0"><i class="pi pi-car mr-2 text-[var(--text-brand)]"></i>Transport Details</h3>
                      <app-status-badge [label]="dashboard()!.transport?.usesTransport ? 'Active Pass' : 'Not Enrolled'" [tone]="dashboard()!.transport?.usesTransport ? 'info' : 'neutral'" />
                    </div>
                    @if (dashboard()!.transport; as t) {
                      @if (t.usesTransport) {
                        <div class="space-y-1.5 text-xs">
                          <div><span class="text-[var(--text-muted)]">Route:</span> <strong>{{ t.routeName || '—' }}</strong></div>
                          <div><span class="text-[var(--text-muted)]">Bus / Pass:</span> <strong>{{ t.busNumber || '—' }}</strong> {{ t.passNumber ? '(' + t.passNumber + ')' : '' }}</div>
                          <div><span class="text-[var(--text-muted)]">Pickup Stop & Time:</span> <strong>{{ t.pickupStop || '—' }} · {{ t.pickupTime || '—' }}</strong></div>
                          <div><span class="text-[var(--text-muted)]">Driver:</span> <strong>{{ t.driverName || '—' }}</strong> {{ t.driverPhone ? '(' + t.driverPhone + ')' : '' }}</div>
                        </div>
                      } @else {
                        <p class="text-xs text-[var(--text-secondary)] m-0">Not subscribed to campus shuttle or bus transport.</p>
                      }
                    } @else {
                      <p class="text-xs text-[var(--text-secondary)] m-0">Not subscribed to campus shuttle or bus transport.</p>
                    }
                  </div>
                  }

                  @if (entitlements.hasFeature(features.LIBRARY_MANAGEMENT)) {
                  <div class="surface-card p-5 space-y-3">
                    <h3 class="text-sm font-semibold m-0"><i class="pi pi-bookmark mr-2 text-[var(--text-brand)]"></i>Library Books</h3>
                    @if (dashboard()!.libraryLoans.length === 0) {
                      <p class="text-xs text-[var(--text-secondary)] m-0">No books currently checked out.</p>
                    } @else {
                      <div class="space-y-2">
                        @for (book of dashboard()!.libraryLoans; track book.id) {
                          <div class="rounded-lg bg-[var(--surface-muted)] p-3 text-xs space-y-1">
                            <div class="flex items-center justify-between gap-2">
                              <span class="font-semibold">{{ book.bookTitle }}</span>
                              <app-status-badge [label]="book.status" [tone]="book.status === 'Returned' ? 'success' : book.status === 'Overdue' ? 'danger' : 'info'" />
                            </div>
                            <div class="text-[var(--text-secondary)]">{{ book.author }} · Code: {{ book.bookCode }}</div>
                            <div class="text-[var(--text-muted)]">Due: {{ book.dueDate }} @if (book.fineAmount > 0) { · Fine: {{ book.fineAmount }} }</div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                  }
                </div>
              </p-tabpanel>
              }

              <!-- 5. Documents & Certificates -->
              <p-tabpanel value="docs">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Verified Student Documents</h3>
                    @if (dashboard()!.documents.length === 0) {
                      <app-empty-state title="No documents uploaded" description="Uploaded identity, academic, and migration files appear here." icon="pi pi-folder" />
                    } @else {
                      @for (doc of dashboard()!.documents; track doc.id) {
                        <div class="surface-card p-3.5 flex items-center justify-between gap-3">
                          <div class="min-w-0">
                            <div class="text-sm font-medium truncate">{{ doc.documentName }}</div>
                            <div class="text-xs text-[var(--text-secondary)]">{{ doc.documentCategory }} · {{ doc.fileName }}</div>
                          </div>
                          <div class="flex items-center gap-2 shrink-0">
                            <app-status-badge [label]="doc.status" [tone]="doc.status === 'Verified' ? 'success' : doc.status === 'Rejected' ? 'danger' : 'warning'" />
                            <p-button icon="pi pi-download" [rounded]="true" [text]="true" size="small" ariaLabel="Download document" (onClick)="downloadDocument(doc)" />
                          </div>
                        </div>
                      }
                    }
                  </div>

                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Issued Certificates</h3>
                    @if (dashboard()!.certificates.length === 0) {
                      <app-empty-state title="No certificates issued" description="Official Bonafide, Study, or Transfer certificates issued by your college appear here." icon="pi pi-verified" />
                    } @else {
                      @for (cert of dashboard()!.certificates; track cert.id) {
                        <div class="surface-card p-4 space-y-2">
                          <div class="flex items-center justify-between gap-2">
                            <span class="font-semibold text-sm">{{ cert.title }}</span>
                            <app-status-badge [label]="cert.status" [tone]="cert.status === 'Issued' ? 'success' : 'danger'" />
                          </div>
                          <p class="text-xs text-[var(--text-secondary)] m-0">{{ cert.renderedBody }}</p>
                          <div class="flex items-center justify-between text-[11px] text-[var(--text-muted)]">
                            <span>{{ cert.certificateNumber }} · Verify: {{ cert.verificationCode }}</span>
                            <p-button label="Print View" icon="pi pi-print" [text]="true" size="small" (onClick)="previewCertificate(cert)" />
                          </div>
                        </div>
                      }
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 6. Notifications, Announcements & Support Requests -->
              <p-tabpanel value="inbox">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Personal Notifications</h3>
                    @if (dashboard()!.notifications.length === 0) {
                      <app-empty-state title="Inbox clear" description="Direct messages from faculty and registrar appear here." icon="pi pi-bell" />
                    } @else {
                      @for (msg of dashboard()!.notifications; track msg.id) {
                        <div class="surface-card p-3.5 space-y-1.5" [class.border-indigo-400]="!msg.isRead">
                          <div class="flex items-center justify-between gap-2">
                            <span class="font-semibold text-xs">{{ msg.subject }}</span>
                            <app-status-badge [label]="msg.isRead ? 'Read' : 'New'" [tone]="msg.isRead ? 'neutral' : 'info'" />
                          </div>
                          <p class="text-xs text-[var(--text-secondary)] m-0">{{ msg.messageBody }}</p>
                          <div class="flex items-center justify-between text-[11px] text-[var(--text-muted)]">
                            <span>{{ msg.channel }} · {{ msg.sentAtUtc | date: 'short' }}</span>
                            @if (!msg.isRead && !canPreviewDirectory()) {
                              <p-button label="Mark Read" [text]="true" size="small" (onClick)="markRead(msg)" />
                            }
                          </div>
                        </div>
                      }
                    }
                  </div>

                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">College Announcements</h3>
                    @if (dashboard()!.announcements.length === 0) {
                      <app-empty-state title="No active announcements" description="Published college circulars appear here." icon="pi pi-megaphone" />
                    } @else {
                      @for (ann of dashboard()!.announcements; track ann.id) {
                        <div class="surface-card p-3.5 space-y-1.5">
                          <div class="flex items-center justify-between gap-2">
                            <span class="font-semibold text-xs">{{ ann.title }}</span>
                            @if (ann.isPinned) {
                              <app-status-badge label="Pinned" tone="warning" [dot]="false" />
                            }
                          </div>
                          <p class="text-xs text-[var(--text-secondary)] m-0">{{ ann.summary }}</p>
                          <div class="text-[11px] text-[var(--text-muted)]">{{ ann.category }} · {{ ann.publishedAtUtc | date: 'mediumDate' }}</div>
                        </div>
                      }
                    }
                  </div>

                  <div class="space-y-3">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Support & Certificate Requests</h3>
                      @if (!canPreviewDirectory()) {
                        <p-button label="New Request" icon="pi pi-plus" size="small" (onClick)="requestModalOpen = true" />
                      }
                    </div>
                    @if (dashboard()!.supportRequests.length === 0) {
                      <app-empty-state title="No requests submitted" description="Request Bonafide certificates, leave, or campus support." icon="pi pi-ticket" />
                    } @else {
                      @for (sr of dashboard()!.supportRequests; track sr.id) {
                        <div class="surface-card p-3.5 space-y-1.5">
                          <div class="flex items-center justify-between gap-2">
                            <span class="font-mono text-[11px] text-[var(--text-brand)]">{{ sr.requestNumber }}</span>
                            <app-status-badge [label]="sr.status" [tone]="requestTone(sr.status)" />
                          </div>
                          <div class="font-semibold text-xs">{{ sr.subject }}</div>
                          <p class="text-xs text-[var(--text-secondary)] m-0">{{ sr.description }}</p>
                          @if (sr.resolutionNotes) {
                            <div class="text-[11px] text-emerald-700 dark:text-emerald-400">Reply: {{ sr.resolutionNotes }}</div>
                          }
                          @if (!canPreviewDirectory() && (sr.status === 'Submitted' || sr.status === 'InReview')) {
                            <div class="flex justify-end">
                              <p-button label="Cancel" severity="secondary" [text]="true" size="small" (onClick)="cancelRequest(sr)" />
                            </div>
                          }
                        </div>
                      }
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- 7. Profile Settings -->
              <p-tabpanel value="settings">
                <div class="max-w-2xl space-y-4 pt-4">
                  <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                    <div>
                      <label for="sp-phone" class="block text-xs font-medium mb-1">Primary Phone *</label>
                      <input id="sp-phone" pInputText [(ngModel)]="profileForm.phoneNumber" class="w-full" />
                    </div>
                    <div>
                      <label for="sp-alt-phone" class="block text-xs font-medium mb-1">Alternate Phone</label>
                      <input id="sp-alt-phone" pInputText [(ngModel)]="profileForm.alternatePhone" class="w-full" />
                    </div>
                    <div class="sm:col-span-2">
                      <label for="sp-addr1" class="block text-xs font-medium mb-1">Address Line 1 *</label>
                      <input id="sp-addr1" pInputText [(ngModel)]="profileForm.addressLine1" class="w-full" />
                    </div>
                    <div class="sm:col-span-2">
                      <label for="sp-addr2" class="block text-xs font-medium mb-1">Address Line 2</label>
                      <input id="sp-addr2" pInputText [(ngModel)]="profileForm.addressLine2" class="w-full" />
                    </div>
                    <div>
                      <label for="sp-city" class="block text-xs font-medium mb-1">City *</label>
                      <input id="sp-city" pInputText [(ngModel)]="profileForm.city" class="w-full" />
                    </div>
                    <div>
                      <label for="sp-state" class="block text-xs font-medium mb-1">State *</label>
                      <input id="sp-state" pInputText [(ngModel)]="profileForm.state" class="w-full" />
                    </div>
                    <div>
                      <label for="sp-country" class="block text-xs font-medium mb-1">Country *</label>
                      <input id="sp-country" pInputText [(ngModel)]="profileForm.country" class="w-full" />
                    </div>
                    <div>
                      <label for="sp-zip" class="block text-xs font-medium mb-1">Postal Code</label>
                      <input id="sp-zip" pInputText [(ngModel)]="profileForm.postalCode" class="w-full" />
                    </div>
                  </div>
                  @if (!canPreviewDirectory()) {
                    <div class="flex justify-end">
                      <p-button label="Save Contact Settings" icon="pi pi-check" [loading]="saving()" (onClick)="saveOwnProfile()" />
                    </div>
                  } @else {
                    <p class="text-xs text-[var(--text-muted)] m-0">Admin preview mode: edit student contact details from the Student 360° Profile page.</p>
                  }
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        </section>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="requestModalOpen" header="Submit Support / Certificate Request" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-4">
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label for="sr-cat" class="block text-xs font-medium mb-1">Category</label>
              <p-select inputId="sr-cat" [options]="requestCategories" [(ngModel)]="newRequest.category" styleClass="w-full" />
            </div>
            <div>
              <label for="sr-pri" class="block text-xs font-medium mb-1">Priority</label>
              <p-select inputId="sr-pri" [options]="['Low', 'Normal', 'High', 'Urgent']" [(ngModel)]="newRequest.priority" styleClass="w-full" />
            </div>
          </div>
          <div>
            <label for="sr-sub" class="block text-xs font-medium mb-1">Subject *</label>
            <input id="sr-sub" pInputText [(ngModel)]="newRequest.subject" class="w-full" />
          </div>
          <div>
            <label for="sr-desc" class="block text-xs font-medium mb-1">Details *</label>
            <textarea id="sr-desc" pTextarea rows="4" [(ngModel)]="newRequest.description" class="w-full"></textarea>
          </div>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="requestModalOpen = false" />
            <p-button label="Submit Request" icon="pi pi-send" [loading]="saving()" [disabled]="!newRequest.subject || !newRequest.description" (onClick)="submitOwnRequest()" />
          </div>
        </div>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="assignmentModalOpen" header="Submit Assignment" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        @if (activeAssignment(); as asg) {
          <div class="space-y-4">
            <div class="text-xs text-[var(--text-secondary)]">
              <strong class="text-[var(--text-primary)]">{{ asg.title }}</strong> · {{ asg.subjectName }}
            </div>
            <div>
              <label for="asg-notes" class="block text-xs font-medium mb-1">Submission Notes / Repository / Response *</label>
              <textarea id="asg-notes" pTextarea rows="5" [(ngModel)]="assignmentNotes" class="w-full"></textarea>
            </div>
            <div class="flex justify-end gap-2">
              <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="assignmentModalOpen = false" />
              <p-button label="Submit Assignment" icon="pi pi-check" [loading]="saving()" [disabled]="!assignmentNotes.trim()" (onClick)="saveAssignmentSubmission()" />
            </div>
          </div>
        }
      </p-dialog>
    </div>
  `
})
export class StudentPortalPage implements OnInit {
  private readonly studentsApi = inject(StudentsApiService);
  private readonly auth = inject(AuthService);
  private readonly context = inject(AdminCollegeContextService);
  protected readonly entitlements = inject(SubscriptionEntitlementService);
  protected readonly features = SAAS_FEATURES;
  private readonly toast = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected activeTab = 'overview';
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly dashboard = signal<StudentPortalDashboard | null>(null);
  protected readonly directoryStudents = signal<StudentListItem[]>([]);

  protected selectedStudentId: string | null = null;
  protected requestModalOpen = false;
  protected assignmentModalOpen = false;
  protected readonly activeAssignment = signal<StudentAssignment | null>(null);
  protected assignmentNotes = '';

  protected profileForm = {
    phoneNumber: '',
    alternatePhone: '',
    addressLine1: '',
    addressLine2: '',
    city: '',
    state: '',
    country: '',
    postalCode: ''
  };

  protected newRequest: {
    category: StudentRequestCategory;
    priority: StudentRequestPriority;
    subject: string;
    description: string;
  } = {
    category: 'GeneralSupport',
    priority: 'Normal',
    subject: '',
    description: ''
  };

  protected readonly requestCategories: StudentRequestCategory[] = [
    'BonafideCertificate',
    'TransferCertificate',
    'Transcript',
    'IdCardReissue',
    'BranchTransfer',
    'LeaveOfAbsence',
    'FeeInstallment',
    'HostelOrTransport',
    'AcademicSupport',
    'GeneralSupport'
  ];

  protected readonly canPreviewDirectory = computed(() =>
    this.auth.hasPermission('students.read')
  );

  protected readonly attendanceDashOffset = computed(() => {
    const pct = this.dashboard()?.overview?.attendancePercentage ?? 0;
    const circumference = 251.33;
    return circumference - (Math.max(0, Math.min(100, pct)) / 100) * circumference;
  });

  protected readonly courseAttendanceBars = computed<BarDatum[]>(() =>
    (this.dashboard()?.courseResults ?? [])
      .filter((c) => c.attendancePercentage !== null && c.attendancePercentage !== undefined)
      .map((c) => ({
        label: `${c.subjectCode} · ${c.subjectName}`,
        value: Math.round(c.attendancePercentage ?? 0),
        subLabel: `${c.letterGrade ?? 'In Progress'}`
      }))
  );

  async ngOnInit(): Promise<void> {
    if (this.canPreviewDirectory()) {
      await this.context.ensureInitialized();
      await this.loadDirectoryPreviewList();
    }
    await this.loadDashboard();
  }

  async onCollegeChanged(): Promise<void> {
    this.selectedStudentId = null;
    await this.loadDirectoryPreviewList();
    await this.loadDashboard();
  }

  async loadDirectoryPreviewList(): Promise<void> {
    try {
      const list = await firstValueFrom(
        this.studentsApi.getStudents({
          collegeId: this.context.selectedCollegeId(),
          pageNumber: 1,
          pageSize: 50
        })
      );
      this.directoryStudents.set(list.items);
      if (!this.selectedStudentId && list.items.length > 0) {
        this.selectedStudentId = list.items[0].id;
      }
    } catch {
      this.directoryStudents.set([]);
    }
  }

  async loadDashboard(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const collegeId = this.canPreviewDirectory() ? this.context.selectedCollegeId() : null;
      const dash = await firstValueFrom(
        this.studentsApi.getPortalDashboard(this.selectedStudentId, collegeId)
      );
      this.dashboard.set(dash);
      if (dash.studentProfile) {
        const p = dash.studentProfile;
        this.profileForm = {
          phoneNumber: p.phoneNumber,
          alternatePhone: p.alternatePhone ?? '',
          addressLine1: p.addressLine1,
          addressLine2: p.addressLine2 ?? '',
          city: p.city,
          state: p.state,
          country: p.country,
          postalCode: p.postalCode ?? ''
        };
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  openSubmitAssignment(asg: StudentAssignment): void {
    this.activeAssignment.set(asg);
    this.assignmentNotes = asg.submissionNotes ?? '';
    this.assignmentModalOpen = true;
  }

  async saveAssignmentSubmission(): Promise<void> {
    const asg = this.activeAssignment();
    if (!asg) return;
    this.saving.set(true);
    try {
      await firstValueFrom(this.studentsApi.submitAssignment(asg.id, this.assignmentNotes));
      this.assignmentModalOpen = false;
      this.toast.success('Assignment submitted', asg.title);
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Submission failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async submitOwnRequest(): Promise<void> {
    this.saving.set(true);
    try {
      const res = await firstValueFrom(this.studentsApi.submitSelfRequest(this.newRequest));
      this.requestModalOpen = false;
      this.newRequest = { category: 'GeneralSupport', priority: 'Normal', subject: '', description: '' };
      this.toast.success('Request submitted', res.requestNumber);
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Submission failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async cancelRequest(req: StudentRequestItem): Promise<void> {
    try {
      await firstValueFrom(this.studentsApi.cancelSelfRequest(req.id));
      this.toast.info('Request cancelled', req.requestNumber);
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Cancel failed', parseApiError(err).detail);
    }
  }

  async markRead(msg: StudentCommunication): Promise<void> {
    try {
      await firstValueFrom(this.studentsApi.markNotificationRead(msg.id));
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Update failed', parseApiError(err).detail);
    }
  }

  async saveOwnProfile(): Promise<void> {
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.studentsApi.updateSelfProfile({
          phoneNumber: this.profileForm.phoneNumber,
          alternatePhone: this.profileForm.alternatePhone || null,
          addressLine1: this.profileForm.addressLine1,
          addressLine2: this.profileForm.addressLine2 || null,
          city: this.profileForm.city,
          state: this.profileForm.state,
          country: this.profileForm.country,
          postalCode: this.profileForm.postalCode || null
        })
      );
      this.toast.success('Profile updated', 'Contact information saved.');
      await this.loadDashboard();
    } catch (err) {
      this.toast.error('Update failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async downloadDocument(doc: StudentDocument): Promise<void> {
    try {
      const blob = this.canPreviewDirectory()
        ? await firstValueFrom(this.studentsApi.downloadDocument(doc.id, this.context.selectedCollegeId()))
        : await firstValueFrom(this.studentsApi.downloadOwnDocument(doc.id));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = doc.fileName;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      this.toast.error('Download failed', parseApiError(err).detail);
    }
  }

  previewCertificate(cert: StudentCertificate): void {
    this.toast.info(cert.title, `${cert.certificateNumber} · Verification: ${cert.verificationCode}`);
  }

  assignmentTone(status: string): BadgeTone {
    switch (status) {
      case 'Graded':
        return 'success';
      case 'Submitted':
        return 'info';
      case 'Late':
      case 'Missing':
        return 'danger';
      default:
        return 'warning';
    }
  }

  requestTone(status: string): BadgeTone {
    switch (status) {
      case 'Completed':
      case 'Approved':
        return 'success';
      case 'InReview':
        return 'info';
      case 'Submitted':
        return 'warning';
      case 'Rejected':
        return 'danger';
      default:
        return 'neutral';
    }
  }
}
